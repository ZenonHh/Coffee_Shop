using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoffeeShop.Data;
using CoffeeShop.Data.Entities;
using CoffeeShop.Business.ViewModels;
using CoffeeShop.Business.Services;

namespace CoffeeShop.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class VouchersController : Controller
{
    private readonly CoffeeShopDbContext _context;
    private readonly PromotionPricingService _pricingService;

    public VouchersController(CoffeeShopDbContext context, PromotionPricingService pricingService)
    {
        _context = context;
        _pricingService = pricingService;
    }

    public async Task<IActionResult> Index(int? editId, int page = 1, string? programStatus = null, string? programType = null)
    {
        const int pageSize = 10;
        var totalCount = await _context.Vouchers.CountAsync();
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize)));
        var vouchers = await GetVouchersAsync(page, pageSize);
        ViewBag.ProgramVouchers = await GetVouchersAsync(1, totalCount);
        ViewBag.Pagination = new PaginationViewModel { PageNumber = page, PageSize = pageSize, TotalCount = totalCount };
        ViewBag.Stats = await GetStatisticsAsync();

        var programsQuery = _context.PromotionPrograms
            .Include(p => p.Vouchers)
            .Include(p => p.PromotionProducts)
            .Include(p => p.OrderDiscountTiers)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(programStatus))
            programsQuery = programsQuery.Where(p => p.Status == programStatus);
        if (programType == "order_threshold")
            programsQuery = programsQuery.Where(p => p.OrderDiscountTiers.Any()
                || p.OrderDiscountValue.HasValue
                || p.DiscountType == "order_threshold");
        else if (programType is "percent" or "fixed")
            programsQuery = programsQuery.Where(p => p.DiscountType == programType);

        ViewBag.ProgramStatusFilter = programStatus;
        ViewBag.ProgramTypeFilter = programType;
        ViewBag.PromotionPrograms = await programsQuery.OrderByDescending(p => p.MaCTKM).ToListAsync();
        ViewBag.AllProductsForPicker = await _context.Products
            .AsNoTracking()
            .Where(p => p.TrangThai && p.MaLoaiSP != 9)
            .OrderBy(p => p.TenSP)
            .Select(p => new
            {
                p.MaSP,
                p.TenSP,
                p.HinhAnh,
                GiaBan = p.Variants.Where(v => v.TrangThai).OrderBy(v => v.MaBienThe).Select(v => (decimal?)v.GiaBan).FirstOrDefault() ?? 0m
            })
            .ToListAsync();
        ViewBag.PromotedProducts = await GetPromotedProductsAsync();
        ViewBag.PromoOrders = await GetPromoOrdersAsync();
        if (editId.HasValue)
            ViewBag.EditVoucher = await _context.Vouchers.AsNoTracking()
                .Include(voucher => voucher.CustomerAssignments)
                .FirstOrDefaultAsync(voucher => voucher.MaVoucher == editId.Value);
        ViewBag.CustomerOptions = await GetCustomerOptionsAsync();
        ViewBag.TargetCustomerId = (ViewBag.EditVoucher as Voucher)?.MaKH;
        ViewBag.IssueToCustomer = ViewBag.TargetCustomerId != null;
        return View(vouchers);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        Voucher voucher,
        string? usageType = null,
        string? audienceType = "all",
        string? audienceTier = null,
        int[]? selectedCustomerIds = null)
    {
        voucher.UsageType = usageType == "single" ? "single" : "multi";
        voucher.MaKH = null;
        await ValidateAndSetAudienceAsync(voucher, audienceType, audienceTier, selectedCustomerIds);
        if (voucher.UsageType == "single")
        {
            voucher.SoLuongToiDa = 1;
        }
        else if (voucher.SoLuongToiDa <= 1)
        {
            voucher.SoLuongToiDa = 100;
        }
        voucher.IsRedeemableByPoints = false;
        voucher.PointsCost = 0;
        Normalize(voucher);
        await ApplyPromotionDatesAsync(voucher);
        ValidateVoucher(voucher);
        if (await _context.Vouchers.AnyAsync(v => v.MaCode == voucher.MaCode)) ModelState.AddModelError(nameof(Voucher.MaCode), "Mã voucher đã tồn tại.");
        if (!ModelState.IsValid) return await InvalidFormAsync(voucher);
        _context.Vouchers.Add(voucher);
        foreach (var customerId in selectedCustomerIds?.Distinct() ?? Enumerable.Empty<int>())
        {
            voucher.CustomerAssignments.Add(new VoucherCustomer { MaKH = customerId });
        }
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã tạo voucher {voucher.MaCode} ({voucher.UsageTypeLabel}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Voucher voucher,
        string? usageType = null,
        string? audienceType = "all",
        string? audienceTier = null,
        int[]? selectedCustomerIds = null)
    {
        voucher.UsageType = usageType == "single" ? "single" : "multi";
        var existing = await _context.Vouchers
            .Include(item => item.CustomerAssignments)
            .FirstOrDefaultAsync(item => item.MaVoucher == voucher.MaVoucher);
        if (existing == null) return NotFound();
        voucher.IsRedeemableByPoints = existing.IsRedeemableByPoints;
        voucher.PointsCost = existing.PointsCost;

        voucher.MaKH = null;
        await ValidateAndSetAudienceAsync(voucher, audienceType, audienceTier, selectedCustomerIds);
        await ApplyPromotionDatesAsync(voucher);
        if (existing.SoLuongDaDung > 0
            && (existing.AudienceType != voucher.AudienceType || existing.AudienceTier != voucher.AudienceTier))
        {
            ModelState.AddModelError(nameof(Voucher.AudienceType), "Không thể đổi đối tượng sau khi voucher đã được sử dụng.");
        }
        if (voucher.UsageType == "single")
        {
            voucher.SoLuongToiDa = 1;
        }
        else if (voucher.SoLuongToiDa <= 1)
        {
            voucher.SoLuongToiDa = 100;
        }
        Normalize(voucher);
        ValidateVoucher(voucher);
        if (voucher.SoLuongToiDa < existing.SoLuongDaDung)
            ModelState.AddModelError(nameof(Voucher.SoLuongToiDa), "Số lượt tối đa không thể thấp hơn số lượt đã dùng.");
        if (await _context.Vouchers.AnyAsync(v => v.MaCode == voucher.MaCode && v.MaVoucher != voucher.MaVoucher)) ModelState.AddModelError(nameof(Voucher.MaCode), "Mã voucher đã tồn tại.");
        if (!ModelState.IsValid) return await InvalidFormAsync(voucher);

        existing.MaCode = voucher.MaCode;
        existing.MaKH = voucher.MaKH;
        existing.AudienceType = voucher.AudienceType;
        existing.AudienceTier = voucher.AudienceTier;
        existing.MaCTKM = voucher.MaCTKM;
        existing.LoaiGiamGia = voucher.LoaiGiamGia;
        existing.PhanLoaiGiam = voucher.PhanLoaiGiam;
        existing.GiaTriGiam = voucher.GiaTriGiam;
        existing.TenChuongTrinh = voucher.TenChuongTrinh;
        existing.NgayBatDau = voucher.NgayBatDau;
        existing.NgayKetThuc = voucher.NgayKetThuc;
        existing.DonToiThieu = voucher.DonToiThieu;
        existing.GiamToiDa = voucher.GiamToiDa;
        existing.UsageType = voucher.UsageType;
        existing.SoLuongToiDa = voucher.SoLuongToiDa;
        existing.TrangThai = voucher.TrangThai;
        var selectedIds = selectedCustomerIds?.Distinct().ToHashSet() ?? new HashSet<int>();
        foreach (var assignment in existing.CustomerAssignments.Where(item => !item.IsUsed).ToList())
        {
            if (existing.AudienceType != "selected" || !selectedIds.Contains(assignment.MaKH))
                existing.CustomerAssignments.Remove(assignment);
        }
        if (existing.AudienceType == "selected")
        {
            var existingIds = existing.CustomerAssignments.Select(item => item.MaKH).ToHashSet();
            foreach (var customerId in selectedIds.Where(id => !existingIds.Contains(id)))
                existing.CustomerAssignments.Add(new VoucherCustomer { MaVoucher = existing.MaVoucher, MaKH = customerId });
        }
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật voucher {voucher.MaCode} ({voucher.UsageTypeLabel}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleProgramStatus(int id)
    {
        var program = await _context.PromotionPrograms.FindAsync(id);
        if (program == null) return NotFound();

        var isCurrentlyActive = string.Equals(program.Status, "active", StringComparison.OrdinalIgnoreCase) && program.TrangThai;
        program.Status = isCurrentlyActive ? "paused" : "active";
        program.TrangThai = !isCurrentlyActive;
        await _context.SaveChangesAsync();
        TempData["Success"] = isCurrentlyActive
            ? $"Đã ngừng chương trình {program.TenCTKM}."
            : $"Đã kích hoạt chương trình {program.TenCTKM}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProgram(int id)
    {
        var program = await _context.PromotionPrograms
            .Include(p => p.Vouchers)
            .Include(p => p.PromotionProducts)
            .FirstOrDefaultAsync(p => p.MaCTKM == id);
        if (program == null) return NotFound();

        var linkedVoucherIds = program.Vouchers.Select(v => v.MaVoucher).ToList();
        var hasUsage = program.Vouchers.Any(v => v.SoLuongDaDung > 0)
            || await _context.Orders.AnyAsync(o => o.MaCTKM == id || (o.MaVoucher.HasValue && linkedVoucherIds.Contains(o.MaVoucher.Value)));

        if (hasUsage)
        {
            program.Status = "paused";
            program.TrangThai = false;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Chương trình \"{program.TenCTKM}\" đã phát sinh lượt dùng nên hệ thống chuyển sang trạng thái Đã ngừng để giữ lịch sử hóa đơn.";
            return RedirectToAction(nameof(Index));
        }

        if (program.PromotionProducts.Any())
            _context.PromotionProducts.RemoveRange(program.PromotionProducts);
        foreach (var voucher in program.Vouchers)
            voucher.MaCTKM = null;

        _context.PromotionPrograms.Remove(program);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã xóa chương trình \"{program.TenCTKM}\".";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UnlinkProgramProduct(int id)
    {
        var link = await _context.PromotionProducts.FindAsync(id);
        if (link == null) return NotFound();

        _context.PromotionProducts.Remove(link);
        await _context.SaveChangesAsync();
        return Json(new { success = true, id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProgram(
        int maCTKM,
        string tenCTKM,
        string discountType,
        decimal discountValue,
        decimal? maxDiscountAmount,
        decimal minOrderAmount,
        string status,
        DateTime? ngayBatDau,
        DateTime? ngayKetThuc,
        List<int>? selectedProductIds,
        string? configScope = null,
        bool configureAllTypes = false,
        decimal? fixedDiscountValue = null,
        List<int>? selectedFixedProductIds = null,
        decimal? orderDiscountValue = null,
        decimal? orderMinOrderAmount = null,
        string? programVoucherCode = null,
        string? programVoucherName = null,
        int? programVoucherDiscountType = null,
        decimal? programVoucherDiscountValue = null,
        decimal? programVoucherMinOrderAmount = null,
        decimal? programVoucherMaxDiscountAmount = null,
        string? programVoucherUsageType = null,
        int? programVoucherMaxUses = null)
    {
        if (string.IsNullOrWhiteSpace(tenCTKM))
        {
            TempData["Error"] = "Tên chương trình khuyến mãi không được để trống.";
            return RedirectToAction(nameof(Index));
        }
        if (ngayBatDau.HasValue && ngayKetThuc.HasValue && ngayBatDau >= ngayKetThuc)
        {
            TempData["Error"] = "Thời gian kết thúc phải sau thời gian bắt đầu.";
            return RedirectToAction(nameof(Index));
        }

        configureAllTypes = configureAllTypes && maCTKM == 0;
        var fixedProductIds = (selectedFixedProductIds ?? new List<int>()).Distinct().ToHashSet();
        var configuredFixedValue = Math.Max(0m, fixedDiscountValue ?? 0m);
        var configuredOrderValue = Math.Max(0m, orderDiscountValue ?? 0m);
        var configuredOrderMinimum = Math.Max(0m, orderMinOrderAmount ?? 0m);
        var normalizedVoucherCode = programVoucherCode?.Trim().ToUpperInvariant();
        var hasVoucherConfiguration = !string.IsNullOrWhiteSpace(normalizedVoucherCode)
            || !string.IsNullOrWhiteSpace(programVoucherName)
            || programVoucherDiscountValue.GetValueOrDefault() > 0m
            || programVoucherMinOrderAmount.GetValueOrDefault() > 0m
            || programVoucherMaxDiscountAmount.GetValueOrDefault() > 0m;
        var configuredVoucherType = programVoucherDiscountType is >= 1 and <= 3 ? programVoucherDiscountType.Value : 1;
        var configuredVoucherValue = Math.Max(0m, programVoucherDiscountValue ?? 0m);
        var configuredVoucherMinOrder = Math.Max(0m, programVoucherMinOrderAmount ?? 0m);
        var configuredVoucherMaxDiscount = programVoucherMaxDiscountAmount > 0m ? programVoucherMaxDiscountAmount : null;

        if (configureAllTypes)
        {
            if (hasVoucherConfiguration
                && (string.IsNullOrWhiteSpace(normalizedVoucherCode)
                    || string.IsNullOrWhiteSpace(programVoucherName)
                    || configuredVoucherValue <= 0m
                    || (configuredVoucherType == 1 && configuredVoucherValue > 100m)
                    || (configuredVoucherType == 3 && configuredVoucherMinOrder <= 0m)
                    || (programVoucherMaxUses.HasValue && programVoucherMaxUses.Value < 1)))
            {
                TempData["Error"] = "Cấu hình voucher cần có mã, tên, giá trị giảm hợp lệ và đơn tối thiểu lớn hơn 0 nếu là voucher giảm theo hóa đơn.";
                return RedirectToAction(nameof(Index));
            }
            if (hasVoucherConfiguration && await _context.Vouchers.AnyAsync(v => v.MaCode == normalizedVoucherCode))
            {
                TempData["Error"] = $"Mã voucher {normalizedVoucherCode} đã tồn tại.";
                return RedirectToAction(nameof(Index));
            }
            if ((fixedProductIds.Count > 0) != (configuredFixedValue > 0m))
            {
                TempData["Error"] = "Cấu hình giảm tiền cần có sản phẩm áp dụng và số tiền giảm lớn hơn 0.";
                return RedirectToAction(nameof(Index));
            }
            if ((configuredOrderValue > 0m) != (configuredOrderMinimum > 0m))
            {
                TempData["Error"] = "Cấu hình giảm hóa đơn cần có cả số tiền giảm và đơn tối thiểu lớn hơn 0.";
                return RedirectToAction(nameof(Index));
            }
        }

        var isOrderConfig = configScope == "order" || discountType == "order_threshold";
        discountType = discountType is "percent" or "fixed" ? discountType : "percent";
        if (!configureAllTypes && isOrderConfig && minOrderAmount <= 0)
        {
            TempData["Error"] = "Với loại Giảm theo hóa đơn, đơn tối thiểu phải lớn hơn 0 đ.";
            return RedirectToAction(nameof(Index));
        }
        status = status is "draft" or "active" or "paused" or "expired" ? status : "active";

        PromotionProgram program;
        if (maCTKM > 0)
        {
            var existingProgram = await _context.PromotionPrograms
                .Include(p => p.PromotionProducts)
                .Include(p => p.OrderDiscountTiers)
                .FirstOrDefaultAsync(p => p.MaCTKM == maCTKM);
            if (existingProgram == null) return NotFound();
            program = existingProgram;
        }
        else
        {
            program = new PromotionProgram();
            _context.PromotionPrograms.Add(program);
        }

        program.TenCTKM = tenCTKM.Trim();
        program.Status = status;
        program.TrangThai = status == "active";
        program.NgayBatDau = ngayBatDau;
        program.NgayKetThuc = ngayKetThuc;

        if (configureAllTypes)
        {
            program.DiscountType = "fixed";
            program.DiscountValue = configuredFixedValue;
            program.MaxDiscountAmount = null;
            program.MinOrderAmount = 0m;
            program.OrderDiscountValue = null;
            program.OrderMinOrderAmount = null;
            if (configuredOrderValue > 0m)
            {
                program.OrderDiscountTiers.Add(new PromotionOrderDiscountTier
                {
                    MinOrderAmount = configuredOrderMinimum,
                    DiscountAmount = configuredOrderValue
                });
            }
        }
        else if (isOrderConfig)
        {
            var tier = program.OrderDiscountTiers
                .OrderBy(item => item.MinOrderAmount)
                .FirstOrDefault();
            if (tier == null)
            {
                tier = new PromotionOrderDiscountTier();
                program.OrderDiscountTiers.Add(tier);
            }

            var duplicateThreshold = await _context.PromotionOrderDiscountTiers.AnyAsync(item =>
                item.MaCTKM == program.MaCTKM
                && item.MinOrderAmount == minOrderAmount
                && item.MaMucGiamHD != tier.MaMucGiamHD);
            if (duplicateThreshold)
            {
                TempData["Error"] = "Đã có mức giảm cho ngưỡng đơn hàng này.";
                return RedirectToAction(nameof(Index));
            }

            tier.MinOrderAmount = Math.Max(0m, minOrderAmount);
            tier.DiscountAmount = Math.Max(0m, discountValue);
            program.OrderDiscountValue = null;
            program.OrderMinOrderAmount = null;
        }
        else
        {
            program.DiscountType = discountType;
            program.DiscountValue = Math.Max(0m, discountValue);
            program.MaxDiscountAmount = discountType == "percent" ? maxDiscountAmount : null;
        }

        await _context.SaveChangesAsync();

        if (configureAllTypes)
        {
            var existingLinks = await _context.PromotionProducts
                .Where(pp => pp.MaCTKM == program.MaCTKM && (pp.LoaiGiamGia == 1 || pp.LoaiGiamGia == 2))
                .ToListAsync();
            var desiredLinks = new[] { (Type: 2, Value: configuredFixedValue, ProductIds: fixedProductIds) };
            var maxSortOrder = await _context.PromotionProducts.MaxAsync(pp => (int?)pp.SortOrder) ?? 0;
            foreach (var (type, value, productIds) in desiredLinks)
            {
                var matchingLinks = existingLinks.Where(pp => pp.LoaiGiamGia == type).ToList();
                var toRemove = matchingLinks.Where(pp => !productIds.Contains(pp.MaSP)).ToList();
                if (toRemove.Count > 0) _context.PromotionProducts.RemoveRange(toRemove);

                foreach (var productId in productIds)
                {
                    var existing = matchingLinks.FirstOrDefault(pp => pp.MaSP == productId);
                    if (existing != null)
                    {
                        existing.GiaTriGiam = value;
                        existing.TrangThai = program.TrangThai;
                    }
                    else
                    {
                        maxSortOrder++;
                        _context.PromotionProducts.Add(new PromotionProduct
                        {
                            MaCTKM = program.MaCTKM,
                            MaSP = productId,
                            LoaiGiamGia = type,
                            GiaTriGiam = value,
                            ShowOnStorefront = true,
                            SortOrder = maxSortOrder,
                            TrangThai = program.TrangThai
                        });
                    }
                }
            }
            if (hasVoucherConfiguration)
            {
                program.Vouchers.Add(new Voucher
                {
                    MaCode = normalizedVoucherCode!,
                    TenChuongTrinh = programVoucherName!.Trim(),
                    MaCTKM = program.MaCTKM,
                    LoaiGiamGia = configuredVoucherType,
                    PhanLoaiGiam = configuredVoucherType == 1 ? "PERCENT" : "AMOUNT",
                    GiaTriGiam = configuredVoucherValue,
                    DonToiThieu = configuredVoucherMinOrder,
                    GiamToiDa = configuredVoucherMaxDiscount,
                    NgayBatDau = ngayBatDau,
                    NgayKetThuc = ngayKetThuc,
                    UsageType = programVoucherUsageType == "single" ? "single" : "multi",
                    SoLuongToiDa = programVoucherUsageType == "single"
                        ? 1
                        : Math.Max(2, programVoucherMaxUses ?? 100),
                    TrangThai = program.TrangThai,
                    AudienceType = "all"
                });
            }
            await _context.SaveChangesAsync();
        }
        else if (!isOrderConfig)
        {
            var targetIds = (selectedProductIds ?? new List<int>()).Distinct().ToHashSet();
            var existingLinks = await _context.PromotionProducts.Where(pp => pp.MaCTKM == program.MaCTKM).ToListAsync();
            var toRemove = existingLinks.Where(pp => !targetIds.Contains(pp.MaSP)).ToList();
            if (toRemove.Any()) _context.PromotionProducts.RemoveRange(toRemove);

            var existingProductIds = existingLinks.Select(pp => pp.MaSP).ToHashSet();
            var maxSort = await _context.PromotionProducts.MaxAsync(pp => (int?)pp.SortOrder) ?? 0;
            foreach (var spId in targetIds)
            {
                var existing = existingLinks.FirstOrDefault(pp => pp.MaSP == spId);
                if (existing != null)
                {
                    existing.LoaiGiamGia = discountType == "percent" ? 1 : 2;
                    existing.GiaTriGiam = program.DiscountValue;
                    existing.TrangThai = program.TrangThai;
                }
                else
                {
                    maxSort++;
                    _context.PromotionProducts.Add(new PromotionProduct
                    {
                        MaCTKM = program.MaCTKM,
                        MaSP = spId,
                        LoaiGiamGia = discountType == "percent" ? 1 : 2,
                        GiaTriGiam = program.DiscountValue,
                        ShowOnStorefront = true,
                        SortOrder = maxSort,
                        TrangThai = program.TrangThai
                    });
                }
            }
            await _context.SaveChangesAsync();
        }

        TempData["Success"] = configureAllTypes
            ? $"Đã tạo chương trình \"{program.TenCTKM}\" với các cấu hình giảm giá đã chọn."
            : isOrderConfig
            ? $"Đã lưu cấu hình giảm theo hóa đơn cho chương trình \"{program.TenCTKM}\"."
            : $"Đã lưu cấu hình giảm theo sản phẩm cho chương trình \"{program.TenCTKM}\".";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveOrderDiscountTier(
        int maCTKM,
        int? tierId,
        decimal minOrderAmount,
        decimal discountAmount,
        string tenCTKM,
        string status,
        DateTime? ngayBatDau,
        DateTime? ngayKetThuc)
    {
        if (minOrderAmount <= 0m || discountAmount <= 0m)
            return BadRequest(new { message = "Ngưỡng hóa đơn và số tiền giảm phải lớn hơn 0." });
        if (string.IsNullOrWhiteSpace(tenCTKM))
            return BadRequest(new { message = "Tên chương trình không được để trống." });
        if (ngayBatDau.HasValue && ngayKetThuc.HasValue && ngayBatDau >= ngayKetThuc)
            return BadRequest(new { message = "Thời gian kết thúc phải sau thời gian bắt đầu." });

        var program = await _context.PromotionPrograms
            .Include(item => item.OrderDiscountTiers)
            .FirstOrDefaultAsync(item => item.MaCTKM == maCTKM);
        if (program == null)
            return NotFound(new { message = "Không tìm thấy chương trình khuyến mãi." });

        PromotionOrderDiscountTier? tier = null;
        var requestedTierId = tierId.GetValueOrDefault();
        if (requestedTierId > 0)
        {
            tier = program.OrderDiscountTiers.FirstOrDefault(item => item.MaMucGiamHD == requestedTierId);
            if (tier == null)
                return NotFound(new { message = "Không tìm thấy mức giảm cần sửa." });
        }

        var duplicateThreshold = await _context.PromotionOrderDiscountTiers.AnyAsync(item =>
            item.MaCTKM == maCTKM
            && item.MinOrderAmount == minOrderAmount
            && (!tierId.HasValue || item.MaMucGiamHD != requestedTierId));
        if (duplicateThreshold)
            return Conflict(new { message = "Chương trình đã có mức giảm cho ngưỡng hóa đơn này." });

        if (tier == null)
        {
            tier = new PromotionOrderDiscountTier { MaCTKM = maCTKM };
            program.OrderDiscountTiers.Add(tier);
        }

        tier.MinOrderAmount = minOrderAmount;
        tier.DiscountAmount = discountAmount;
        program.TenCTKM = tenCTKM.Trim();
        program.Status = status == "active" ? "active" : "paused";
        program.TrangThai = program.Status == "active";
        program.NgayBatDau = ngayBatDau;
        program.NgayKetThuc = ngayKetThuc;
        program.OrderDiscountValue = null;
        program.OrderMinOrderAmount = null;
        await _context.SaveChangesAsync();

        return Json(new
        {
            tierId = tier.MaMucGiamHD,
            maCTKM,
            minOrderAmount = tier.MinOrderAmount,
            discountAmount = tier.DiscountAmount,
            tenCTKM = program.TenCTKM,
            status = program.Status,
            isEnabled = program.TrangThai,
            ngayBatDau = program.NgayBatDau?.ToString("yyyy-MM-ddTHH:mm"),
            ngayKetThuc = program.NgayKetThuc?.ToString("yyyy-MM-ddTHH:mm")
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteOrderDiscountTier(int maCTKM, int tierId)
    {
        var program = await _context.PromotionPrograms
            .Include(item => item.OrderDiscountTiers)
            .FirstOrDefaultAsync(item => item.MaCTKM == maCTKM);
        if (program == null)
            return NotFound(new { message = "Không tìm thấy chương trình khuyến mãi." });

        if (tierId > 0)
        {
            var tier = program.OrderDiscountTiers.FirstOrDefault(item => item.MaMucGiamHD == tierId);
            if (tier == null)
                return NotFound(new { message = "Không tìm thấy mức hóa đơn cần xóa." });

            program.OrderDiscountTiers.Remove(tier);
            _context.PromotionOrderDiscountTiers.Remove(tier);
        }
        else if (tierId == 0
            && program.OrderDiscountTiers.Count == 0
            && PromotionPricingService.GetOrderDiscountTiers(program).Count > 0)
        {
            program.OrderDiscountValue = null;
            program.OrderMinOrderAmount = null;
            if (program.DiscountType == "order_threshold")
            {
                program.DiscountType = "fixed";
                program.DiscountValue = 0m;
                program.MinOrderAmount = 0m;
            }
        }
        else
        {
            return NotFound(new { message = "Không tìm thấy mức hóa đơn cần xóa." });
        }

        if (program.OrderDiscountTiers.Count == 0)
        {
            program.OrderDiscountValue = null;
            program.OrderMinOrderAmount = null;
            if (program.DiscountType == "order_threshold")
            {
                program.DiscountType = "fixed";
                program.DiscountValue = 0m;
                program.MinOrderAmount = 0m;
            }
        }

        await _context.SaveChangesAsync();
        return Json(new { success = true, maCTKM, tierId });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleStorefront(int id, bool show)
    {
        var item = await _context.PromotionProducts.FindAsync(id);
        if (item == null) return NotFound();
        item.ShowOnStorefront = show;
        await _context.SaveChangesAsync();
        return Json(new { success = true, show });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateProductOrder([FromBody] List<int> orderedIds)
    {
        if (orderedIds == null || orderedIds.Count == 0) return BadRequest();
        var items = await _context.PromotionProducts.Where(pp => orderedIds.Contains(pp.MaKMSP)).ToListAsync();
        for (int i = 0; i < orderedIds.Count; i++)
        {
            var match = items.FirstOrDefault(x => x.MaKMSP == orderedIds[i]);
            if (match != null) match.SortOrder = i + 1;
        }
        await _context.SaveChangesAsync();
        return Json(new { success = true });
    }

    public class PreviewCartRequest
    {
        public List<PricingCartLineInput> Items { get; set; } = new();
        public string? VoucherCode { get; set; }
    }

    [HttpPost]
    public async Task<IActionResult> PreviewPricing([FromBody] PreviewCartRequest request)
    {
        var now = DateTime.Now;
        var activePromos = await _context.PromotionPrograms.AsNoTracking()
            .Include(p => p.OrderDiscountTiers)
            .Where(p => p.TrangThai && p.Status == "active")
            .ToListAsync();
        var activePromoProducts = await _context.PromotionProducts.AsNoTracking()
            .Where(pp => pp.TrangThai)
            .ToListAsync();

        var prePricing = _pricingService.Calculate(request.Items, activePromos, activePromoProducts, null, now);
        Voucher? voucher = null;
        string? voucherMessage = null;
        if (!string.IsNullOrWhiteSpace(request.VoucherCode))
        {
            var code = request.VoucherCode.Trim().ToUpperInvariant();
            var candidate = await _context.Vouchers.AsNoTracking()
                .Include(v => v.PromotionProgram)
                .FirstOrDefaultAsync(v => v.MaCode == code);
            var validation = _pricingService.ValidateVoucher(candidate, candidate?.PromotionProgram, null, prePricing.SubTotalAfterProductDiscount, now);
            if (validation.IsValid) voucher = candidate;
            else voucherMessage = validation.ErrorMessage;
        }

        var result = _pricingService.Calculate(request.Items, activePromos, activePromoProducts, voucher, now);
        return Json(new
        {
            success = true,
            originalSubTotal = result.OriginalSubTotal,
            productDiscountAmount = result.ProductDiscountAmount,
            selectedProductDiscountMode = result.SelectedProductDiscountMode,
            subTotalAfterProductDiscount = result.SubTotalAfterProductDiscount,
            orderThresholdDiscountAmount = result.OrderThresholdDiscountAmount,
            orderThresholdPromotionName = result.OrderThresholdPromotionName,
            voucherDiscountAmount = result.VoucherDiscountAmount,
            appliedVoucherCode = result.AppliedVoucherCode,
            voucherMessage,
            grandTotal = result.GrandTotal,
            lines = result.Lines
        });
    }

    [HttpGet]
    public IActionResult RunSelfTests() => Json(PromotionPricingUnitTests.RunAll());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var voucher = await _context.Vouchers.FindAsync(id);
        if (voucher != null) { voucher.TrangThai = !voucher.TrangThai; await _context.SaveChangesAsync(); TempData["Success"] = $"Đã {(voucher.TrangThai ? "bật" : "tắt")} voucher {voucher.MaCode}."; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var voucher = await _context.Vouchers.FindAsync(id);
        if (voucher != null)
        {
            if (await _context.Orders.AnyAsync(order => order.MaVoucher == id))
                TempData["Error"] = "Voucher đã được dùng cho hóa đơn nên không thể xóa. Hãy tắt voucher thay thế.";
            else
            {
                _context.Vouchers.Remove(voucher);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã xóa voucher {voucher.MaCode}.";
            }
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> InvalidFormAsync(Voucher voucher)
    {
        ViewBag.EditVoucher = voucher.MaVoucher > 0 ? voucher : null;
        ViewBag.SubmittedVoucher = voucher;
        ViewBag.TargetCustomerId = voucher.MaKH;
        ViewBag.IssueToCustomer = voucher.MaKH.HasValue;
        ViewBag.AudienceType = voucher.AudienceType;
        ViewBag.AudienceTier = voucher.AudienceTier;
        var selectedCustomerIds = Request.Form["selectedCustomerIds"].ToString();
        ViewBag.SelectedCustomerIds = selectedCustomerIds
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Where(value => int.TryParse(value, out _))
            .Select(int.Parse)
            .ToHashSet();
        ViewBag.CustomerOptions = await GetCustomerOptionsAsync();
        ViewBag.FormError = string.Join(" ", ModelState.Values
            .SelectMany(entry => entry.Errors)
            .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Giá trị nhập không hợp lệ." : error.ErrorMessage)
            .Distinct());
        if (string.IsNullOrWhiteSpace(ViewBag.FormError as string))
            ViewBag.FormError = "Vui lòng kiểm tra lại thông tin voucher.";
        ViewBag.Stats = await GetStatisticsAsync();
        ViewBag.PromotionPrograms = await _context.PromotionPrograms
            .Include(program => program.Vouchers)
            .Include(program => program.PromotionProducts)
            .Include(program => program.OrderDiscountTiers)
            .AsNoTracking()
            .OrderByDescending(program => program.MaCTKM)
            .ToListAsync();
        ViewBag.AllProductsForPicker = await _context.Products
            .AsNoTracking()
            .Where(product => product.TrangThai && product.MaLoaiSP != 9)
            .OrderBy(product => product.TenSP)
            .Select(product => new
            {
                product.MaSP,
                product.TenSP,
                product.HinhAnh,
                GiaBan = product.Variants.Where(variant => variant.TrangThai)
                    .OrderBy(variant => variant.MaBienThe)
                    .Select(variant => (decimal?)variant.GiaBan)
                    .FirstOrDefault() ?? 0m
            })
            .ToListAsync();
        ViewBag.PromotedProducts = await GetPromotedProductsAsync();
        ViewBag.PromoOrders = await GetPromoOrdersAsync();
        var totalCount = await _context.Vouchers.CountAsync();
        ViewBag.ProgramVouchers = await GetVouchersAsync(1, totalCount);
        ViewBag.Pagination = new PaginationViewModel
        {
            PageNumber = 1,
            PageSize = 10,
            TotalCount = totalCount
        };
        return View("Index", await GetVouchersAsync(1, 10));
    }

    private Task<List<CustomerOptionViewModel>> GetCustomerOptionsAsync() => _context.Customers
        .AsNoTracking()
        .Where(customer => customer.TrangThai)
        .OrderBy(customer => customer.HoTen)
        .ThenBy(customer => customer.Email)
        .Select(customer => new CustomerOptionViewModel
        {
            MaKH = customer.MaKH,
            HoTen = customer.HoTen,
            Email = customer.Email,
            HangTV = customer.HangTV
        })
        .ToListAsync();

    private async Task ValidateAndSetAudienceAsync(
        Voucher voucher,
        string? audienceType,
        string? audienceTier,
        int[]? selectedCustomerIds)
    {
        var normalizedType = audienceType?.Trim().ToLowerInvariant();
        if (normalizedType is not ("all" or "tier" or "selected"))
        {
            ModelState.AddModelError(nameof(Voucher.AudienceType), "Đối tượng voucher không hợp lệ.");
            normalizedType = "all";
        }

        voucher.AudienceType = normalizedType;
        voucher.AudienceTier = normalizedType == "tier" ? audienceTier?.Trim() : null;

        if (normalizedType == "tier" && !new[] { "Đồng", "Bạc", "Vàng", "Kim Cương" }.Contains(voucher.AudienceTier))
            ModelState.AddModelError(nameof(Voucher.AudienceTier), "Vui lòng chọn hạng thẻ hợp lệ.");

        if (normalizedType == "selected")
        {
            var ids = selectedCustomerIds?.Distinct().ToList() ?? new List<int>();
            var activeCount = await _context.Customers.AsNoTracking()
                .CountAsync(customer => ids.Contains(customer.MaKH) && customer.TrangThai);
            if (ids.Count == 0 || activeCount != ids.Count)
                ModelState.AddModelError("selectedCustomerIds", "Chọn ít nhất một khách hàng đang hoạt động.");
        }
    }

    private async Task ApplyPromotionDatesAsync(Voucher voucher)
    {
        if (!voucher.MaCTKM.HasValue) return;

        var program = await _context.PromotionPrograms.AsNoTracking()
            .FirstOrDefaultAsync(item => item.MaCTKM == voucher.MaCTKM.Value);
        if (program == null)
        {
            ModelState.AddModelError(nameof(Voucher.MaCTKM), "Chương trình khuyến mãi được chọn không còn tồn tại.");
            return;
        }

        voucher.NgayBatDau ??= program.NgayBatDau;
        voucher.NgayKetThuc ??= program.NgayKetThuc;
    }

    private async Task<VoucherStatisticsViewModel> GetStatisticsAsync()
    {
        var all = await _context.Vouchers.AsNoTracking().ToListAsync();
        var now = DateTime.Now;
        var active = all.Count(v =>
            v.TrangThai
            && (!v.NgayBatDau.HasValue || v.NgayBatDau <= now)
            && (!v.NgayKetThuc.HasValue || v.NgayKetThuc >= now)
            && v.SoLuongDaDung < v.SoLuongToiDa);
        var disabled = all.Count(v => !v.TrangThai);
        var expiredOrOut = all.Count(v =>
            v.TrangThai
            && ((v.NgayBatDau.HasValue && v.NgayBatDau > now)
                || (v.NgayKetThuc.HasValue && v.NgayKetThuc < now)
                || v.SoLuongDaDung >= v.SoLuongToiDa));

        var activeProgramsCount = await _context.PromotionPrograms
            .AsNoTracking()
            .CountAsync(p => p.TrangThai
                && (!p.NgayBatDau.HasValue || p.NgayBatDau <= now)
                && (!p.NgayKetThuc.HasValue || p.NgayKetThuc >= now));

        var promotedProductsCount = await _context.PromotionProducts
            .AsNoTracking()
            .Where(pp => pp.TrangThai && (pp.PromotionProgram == null || (pp.PromotionProgram.TrangThai
                && (!pp.PromotionProgram.NgayBatDau.HasValue || pp.PromotionProgram.NgayBatDau <= now)
                && (!pp.PromotionProgram.NgayKetThuc.HasValue || pp.PromotionProgram.NgayKetThuc >= now))))
            .Select(pp => pp.MaSP)
            .Distinct()
            .CountAsync();

        var promoOrdersQuery = _context.Orders
            .AsNoTracking()
            .Where(o => o.TrangThai != "Đã hủy" && (o.MaVoucher != null || o.MaCTKM != null || o.TienGiamGia > 0));
        var promoOrdersCount = await promoOrdersQuery.CountAsync();
        var totalDiscountAmount = await promoOrdersQuery.SumAsync(o => (decimal?)o.TienGiamGia) ?? 0m;

        return new VoucherStatisticsViewModel
        {
            TotalVouchers = all.Count,
            ActiveVouchers = active,
            ActiveProgramsCount = activeProgramsCount,
            PromotedProductsCount = promotedProductsCount,
            PromoOrdersCount = promoOrdersCount,
            TotalDiscountAmount = totalDiscountAmount,
            DisabledVouchers = disabled,
            ExpiredOrOutOfStockVouchers = expiredOrOut,
            SingleUseCount = all.Count(v => v.SoLuongToiDa == 1),
            MultiUseCount = all.Count(v => v.SoLuongToiDa != 1),
            TotalUsedCount = promoOrdersCount,
            TotalMaxUsage = all.Sum(v => v.SoLuongToiDa),
            DiscountType1Count = all.Count(v => v.EffectiveDiscountType == 1),
            DiscountType2Count = all.Count(v => v.EffectiveDiscountType == 2),
            DiscountType3Count = all.Count(v => v.EffectiveDiscountType == 3),
            TopUsedVouchers = all
                .OrderByDescending(v => v.SoLuongDaDung)
                .ThenByDescending(v => v.MaVoucher)
                .Select(v => new VoucherUsageChartItem
                {
                    MaCode = v.MaCode,
                    TenChuongTrinh = v.TenChuongTrinh,
                    SoLuongDaDung = v.SoLuongDaDung,
                    SoLuongToiDa = v.SoLuongToiDa
                })
                .ToList()
        };
    }

    private async Task<List<PromotedProductAdminItemViewModel>> GetPromotedProductsAsync()
    {
        return await _context.PromotionProducts
            .AsNoTracking()
            .Include(pp => pp.Product).ThenInclude(p => p!.Category)
            .Include(pp => pp.Product).ThenInclude(p => p!.Variants)
            .Include(pp => pp.PromotionProgram)
            .Include(pp => pp.Voucher)
            .OrderBy(pp => pp.SortOrder)
            .ThenByDescending(pp => pp.MaKMSP)
            .Select(pp => new PromotedProductAdminItemViewModel
            {
                MaKMSP = pp.MaKMSP,
                MaCTKM = pp.MaCTKM,
                MaSP = pp.MaSP,
                TenSP = pp.Product != null ? pp.Product.TenSP : ("SP #" + pp.MaSP),
                TenLoaiSP = pp.Product != null && pp.Product.Category != null ? pp.Product.Category.TenLoaiSP : "—",
                HinhAnh = pp.Product != null ? pp.Product.HinhAnh : null,
                TenCTKM = pp.PromotionProgram != null ? pp.PromotionProgram.TenCTKM : null,
                MaCode = pp.Voucher != null ? pp.Voucher.MaCode : null,
                LoaiGiamGia = pp.LoaiGiamGia,
                GiaTriGiam = pp.GiaTriGiam > 0 ? pp.GiaTriGiam : (pp.PromotionProgram != null ? pp.PromotionProgram.DiscountValue : 0m),
                GiaGoc = pp.Product != null
                    ? (pp.Product.Variants.Where(v => v.TrangThai).OrderBy(v => v.MaBienThe).Select(v => (decimal?)v.GiaBan).FirstOrDefault() ?? 0m)
                    : 0m,
                ShowOnStorefront = pp.ShowOnStorefront,
                SortOrder = pp.SortOrder,
                TrangThai = pp.TrangThai
            })
            .ToListAsync();
    }

    private async Task<List<PromoOrderAdminItemViewModel>> GetPromoOrdersAsync()
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Voucher)
            .Include(o => o.PromotionProgram)
            .Where(o => o.TrangThai != "Đã hủy"
                && (o.MaVoucher != null || o.MaCTKM != null || o.TienGiamGia > 0))
            .OrderByDescending(o => o.NgayTao)
            .Select(o => new PromoOrderAdminItemViewModel
            {
                MaHD = o.MaHD,
                MaVoucher = o.MaVoucher,
                MaCTKM = o.MaCTKM,
                NgayTao = o.NgayTao,
                HoTenNguoiNhan = o.HoTenNguoiNhan,
                MaCode = o.Voucher != null ? o.Voucher.MaCode : null,
                TenCTKM = o.PromotionProgram != null ? o.PromotionProgram.TenCTKM : (o.Voucher != null ? o.Voucher.TenChuongTrinh : null),
                TongTien = o.TongTien,
                TienGiamGia = o.TienGiamGia,
                TrangThai = o.TrangThai
            })
            .ToListAsync();
    }

    private Task<List<VoucherListItemViewModel>> GetVouchersAsync(int page, int pageSize) => _context.Vouchers
        .Include(voucher => voucher.Customer)
        .Include(voucher => voucher.PromotionProgram)
        .AsNoTracking()
        .OrderByDescending(voucher => voucher.MaVoucher)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(voucher => new VoucherListItemViewModel
        {
            MaVoucher = voucher.MaVoucher,
            MaKH = voucher.MaKH,
            AudienceType = voucher.AudienceType,
            AudienceTier = voucher.AudienceTier,
            AudienceCustomerIds = voucher.CustomerAssignments.Select(target => target.MaKH).ToList(),
            CustomerName = voucher.Customer != null ? voucher.Customer.HoTen : null,
            MaCTKM = voucher.MaCTKM,
            TenCTKM = voucher.PromotionProgram != null ? voucher.PromotionProgram.TenCTKM : null,
            MaCode = voucher.MaCode,
            LoaiGiamGia = voucher.LoaiGiamGia,
            PhanLoaiGiam = voucher.PhanLoaiGiam,
            GiaTriGiam = voucher.GiaTriGiam,
            TenChuongTrinh = voucher.TenChuongTrinh,
            NgayBatDau = voucher.NgayBatDau,
            NgayKetThuc = voucher.NgayKetThuc,
            DonToiThieu = voucher.DonToiThieu,
            GiamToiDa = voucher.GiamToiDa,
            SoLuongToiDa = voucher.SoLuongToiDa,
            SoLuongDaDung = voucher.SoLuongDaDung,
            UsageType = voucher.UsageType,
            IsRedeemableByPoints = voucher.IsRedeemableByPoints,
            PointsCost = voucher.PointsCost,
            TrangThai = voucher.TrangThai
        })
        .ToListAsync();

    private void ValidateVoucher(Voucher voucher)
    {
        if (string.IsNullOrWhiteSpace(voucher.TenChuongTrinh)) ModelState.AddModelError(nameof(Voucher.TenChuongTrinh), "Vui lòng nhập tên voucher / mô tả.");
        if (voucher.PhanLoaiGiam == "PERCENT" && voucher.GiaTriGiam > 100) ModelState.AddModelError(nameof(Voucher.GiaTriGiam), "Phần trăm giảm không được vượt quá 100.");
        if (voucher.GiaTriGiam < 0) ModelState.AddModelError(nameof(Voucher.GiaTriGiam), "Giá trị giảm không được âm.");
        if (voucher.DonToiThieu < 0) ModelState.AddModelError(nameof(Voucher.DonToiThieu), "Đơn tối thiểu không được âm.");
        if (voucher.LoaiGiamGia == 3 && voucher.DonToiThieu <= 0) ModelState.AddModelError(nameof(Voucher.DonToiThieu), "Với loại Giảm theo hóa đơn, đơn tối thiểu phải lớn hơn 0 đ.");
        if (voucher.GiamToiDa < 0) ModelState.AddModelError(nameof(Voucher.GiamToiDa), "Mức giảm tối đa không được âm.");
        if (voucher.SoLuongToiDa < 1) ModelState.AddModelError(nameof(Voucher.SoLuongToiDa), "Số lượt tối đa phải ít nhất là 1.");
        if (voucher.SoLuongDaDung < 0 || voucher.SoLuongDaDung > voucher.SoLuongToiDa) ModelState.AddModelError(nameof(Voucher.SoLuongDaDung), "Số lượt đã dùng không hợp lệ.");
        if (voucher.NgayBatDau.HasValue && voucher.NgayKetThuc.HasValue && voucher.NgayBatDau >= voucher.NgayKetThuc) ModelState.AddModelError(nameof(Voucher.NgayKetThuc), "Ngày kết thúc phải sau ngày bắt đầu.");
    }

    private static void Normalize(Voucher voucher)
    {
        voucher.MaCode = (voucher.MaCode ?? string.Empty).Trim().ToUpperInvariant();
        if (voucher.LoaiGiamGia is not (1 or 2 or 3))
        {
            voucher.LoaiGiamGia = string.Equals((voucher.PhanLoaiGiam ?? "PERCENT").Trim(), "AMOUNT", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
        }
        voucher.PhanLoaiGiam = voucher.LoaiGiamGia == 1 ? "PERCENT" : "AMOUNT";
        voucher.TenChuongTrinh = string.IsNullOrWhiteSpace(voucher.TenChuongTrinh) ? null : voucher.TenChuongTrinh.Trim();
    }
}