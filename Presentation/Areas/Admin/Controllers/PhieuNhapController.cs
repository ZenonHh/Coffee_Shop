using System.Security.Claims;
using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoffeeShop.Data;
using CoffeeShop.Data.Entities;
using CoffeeShop.Business.ViewModels;
using CoffeeShop.Business.Services;

namespace CoffeeShop.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Staff,NhanVien")]
public class PhieuNhapController : Controller
{
    private readonly CoffeeShopDbContext _context;
    private readonly StaffMemberResolver _staffMemberResolver;

    public PhieuNhapController(CoffeeShopDbContext context, StaffMemberResolver staffMemberResolver)
    {
        _context = context;
        _staffMemberResolver = staffMemberResolver;
    }

    public IActionResult Index(int page = 1)
    {
        return RedirectToAction("Index", "NhaCungCap", new { tab = "purchases", purchasePage = page });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateCreateListsAsync();
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return PartialView("_PurchaseCreateModal", new PurchaseCreateViewModel());
        return View(new PurchaseCreateViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PurchaseCreateViewModel model)
    {
        model.Details = model.Details
            .Where(line => line.MaSP.HasValue || line.SoLuong.GetValueOrDefault() > 0 || line.DonGia.GetValueOrDefault() > 0)
            .ToList();
        if (model.Details.Count == 0)
            ModelState.AddModelError(nameof(model.Details), "Phiếu nhập cần ít nhất một dòng hàng.");

        if (!await _context.Suppliers.AsNoTracking().AnyAsync(supplier => supplier.MaNCC == model.MaNCC && supplier.TrangThai == true))
            ModelState.AddModelError(nameof(model.MaNCC), "Nhà cung cấp không tồn tại hoặc đã ngừng hoạt động.");

        var selectedProductIds = model.Details.Where(line => line.MaSP.HasValue).Select(line => line.MaSP!.Value).Distinct().ToList();
        var existingProductIds = await _context.Products.AsNoTracking()
            .Where(product => selectedProductIds.Contains(product.MaSP))
            .Select(product => product.MaSP)
            .ToListAsync();
        var existingProducts = existingProductIds.ToHashSet();
        foreach (var (line, index) in model.Details.Select((line, index) => (line, index)))
        {
            if (line.SoLuong.GetValueOrDefault() <= 0 || line.DonGia.GetValueOrDefault() <= 0)
                ModelState.AddModelError($"Details[{index}]", "Số lượng và đơn giá phải lớn hơn 0.");
            if (!line.MaSP.HasValue || !existingProducts.Contains(line.MaSP.Value))
                ModelState.AddModelError($"Details[{index}].MaSP", "Vui lòng chọn sản phẩm hợp lệ.");
            if (line.SoLuong.HasValue && line.SoLuong.Value != decimal.Truncate(line.SoLuong.Value))
                ModelState.AddModelError($"Details[{index}].SoLuong", "Số lượng sản phẩm phải là số nguyên.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCreateListsAsync();
            return View(model);
        }

        if (!int.TryParse(User.FindFirstValue("AccountId"), out var accountId))
            throw new InvalidOperationException("Tài khoản nội bộ không hợp lệ.");
        var employee = await _staffMemberResolver.EnsureForAccountAsync(accountId);
        var purchase = new Purchase
        {
            MaNCC = model.MaNCC,
            MaNV = employee.MaNV,
            NgayNhap = DateTime.Now,
            NguoiLap = User.Identity?.Name ?? string.Empty,
            GhiChu = string.IsNullOrWhiteSpace(model.GhiChu) ? null : model.GhiChu.Trim(),
            TrangThai = "Chờ duyệt",
            Details = model.Details.Select(line => new PurchaseDetail
            {
                MaSP = line.MaSP!.Value,
                SoLuong = line.SoLuong!.Value,
                DonGia = line.DonGia!.Value,
                ThanhTien = line.SoLuong.Value * line.DonGia.Value
            }).ToList()
        };
        purchase.TongTien = purchase.Details.Sum(detail => detail.ThanhTien);
        _context.Purchases.Add(purchase);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã tạo phiếu nhập #{purchase.MaPN} ở trạng thái chờ duyệt.";
        return RedirectToAction(nameof(Details), new { id = purchase.MaPN });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportExcel(IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Vui lòng chọn tệp Excel cần nhập." });
        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new { message = "Tệp Excel không được vượt quá 5 MB." });
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Chỉ hỗ trợ tệp Excel định dạng .xlsx." });

        try
        {
            using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
                return BadRequest(new { message = "Tệp Excel không có trang tính để đọc." });

            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
            if (lastRow == 0)
                return BadRequest(new { message = "Trang tính Excel đang trống." });

            var headerRow = 0;
            var productIdColumn = 0;
            var productNameColumn = 0;
            var quantityColumn = 0;
            var unitPriceColumn = 0;

            for (var rowNumber = 1; rowNumber <= Math.Min(lastRow, 10); rowNumber++)
            {
                var columns = new Dictionary<string, int>();
                foreach (var cell in worksheet.Row(rowNumber).CellsUsed())
                {
                    var header = NormalizeExcelHeader(cell.GetString());
                    if (!string.IsNullOrEmpty(header) && !columns.ContainsKey(header))
                        columns.Add(header, cell.Address.ColumnNumber);
                }

                var idColumn = FindExcelColumn(columns, "masp", "masanpham", "productid");
                var nameColumn = FindExcelColumn(columns, "tensp", "tensanpham", "productname", "name");
                var qtyColumn = FindExcelColumn(columns, "soluong", "quantity", "qty");
                var priceColumn = FindExcelColumn(columns, "dongia", "gianhap", "unitprice", "price");
                if ((idColumn > 0 || nameColumn > 0) && qtyColumn > 0 && priceColumn > 0)
                {
                    headerRow = rowNumber;
                    productIdColumn = idColumn;
                    productNameColumn = nameColumn;
                    quantityColumn = qtyColumn;
                    unitPriceColumn = priceColumn;
                    break;
                }
            }

            if (headerRow == 0)
                return BadRequest(new
                {
                    message = "Không tìm thấy tiêu đề cột hợp lệ. Cần có Mã SP hoặc Tên sản phẩm, cùng Số lượng và Đơn giá."
                });

            if (lastRow - headerRow > 1000)
                return BadRequest(new { message = "Tệp Excel chỉ được chứa tối đa 1.000 dòng sản phẩm." });

            var products = await _context.Products.AsNoTracking()
                .Select(product => new { product.MaSP, product.TenSP })
                .ToListAsync();
            var productsById = products.ToDictionary(product => product.MaSP);
            var productsByName = products
                .GroupBy(product => NormalizeExcelHeader(product.TenSP))
                .ToDictionary(group => group.Key, group => group.ToList());
            var lines = new List<object>();
            var errors = new List<string>();

            for (var rowNumber = headerRow + 1; rowNumber <= lastRow; rowNumber++)
            {
                var row = worksheet.Row(rowNumber);
                if (row.IsEmpty())
                    continue;

                var productIdCell = productIdColumn > 0 ? worksheet.Cell(rowNumber, productIdColumn) : null;
                var productName = productNameColumn > 0 ? worksheet.Cell(rowNumber, productNameColumn).GetString().Trim() : string.Empty;
                var quantityCell = worksheet.Cell(rowNumber, quantityColumn);
                var unitPriceCell = worksheet.Cell(rowNumber, unitPriceColumn);

                var productId = 0;
                var hasProduct = false;
                if (productIdCell != null && !productIdCell.IsEmpty())
                {
                    if (TryReadExcelDecimal(productIdCell, out var parsedId)
                        && parsedId == decimal.Truncate(parsedId)
                        && parsedId <= int.MaxValue
                        && productsById.TryGetValue((int)parsedId, out var product))
                    {
                        productId = product.MaSP;
                        hasProduct = true;
                    }
                    else
                    {
                        errors.Add($"Dòng {rowNumber}: Mã sản phẩm không hợp lệ hoặc không tồn tại.");
                    }
                }
                else if (!string.IsNullOrWhiteSpace(productName))
                {
                    if (productsByName.TryGetValue(NormalizeExcelHeader(productName), out var matches) && matches.Count == 1)
                    {
                        productId = matches[0].MaSP;
                        hasProduct = true;
                    }
                    else
                    {
                        errors.Add(matches?.Count > 1
                            ? $"Dòng {rowNumber}: Tên sản phẩm bị trùng; hãy dùng Mã SP để xác định chính xác."
                            : $"Dòng {rowNumber}: Không tìm thấy sản phẩm \"{productName}\".");
                    }
                }
                else
                {
                    errors.Add($"Dòng {rowNumber}: Thiếu Mã SP hoặc Tên sản phẩm.");
                }

                if (!TryReadExcelDecimal(quantityCell, out var quantity)
                    || quantity <= 0
                    || quantity != decimal.Truncate(quantity))
                {
                    errors.Add($"Dòng {rowNumber}: Số lượng phải là số nguyên lớn hơn 0.");
                    hasProduct = false;
                }

                if (!TryReadExcelDecimal(unitPriceCell, out var unitPrice) || unitPrice <= 0)
                {
                    errors.Add($"Dòng {rowNumber}: Đơn giá phải lớn hơn 0.");
                    hasProduct = false;
                }

                if (hasProduct
                    && TryReadExcelDecimal(quantityCell, out quantity)
                    && TryReadExcelDecimal(unitPriceCell, out unitPrice)
                    && quantity > 0
                    && unitPrice > 0)
                {
                    lines.Add(new { maSP = productId, soLuong = quantity, donGia = unitPrice });
                }
            }

            if (errors.Count > 0)
                return BadRequest(new { message = "Có dòng dữ liệu chưa hợp lệ; vui lòng kiểm tra tệp Excel.", errors });
            if (lines.Count == 0)
                return BadRequest(new { message = "Không tìm thấy dòng sản phẩm nào trong tệp Excel." });

            return Ok(new { lines });
        }
        catch (IOException)
        {
            return BadRequest(new { message = "Không thể đọc tệp Excel. Vui lòng kiểm tra định dạng và thử lại." });
        }
        catch (ArgumentException)
        {
            return BadRequest(new { message = "Tệp Excel không đúng định dạng .xlsx hoặc bị hỏng." });
        }
        catch (FormatException)
        {
            return BadRequest(new { message = "Tệp Excel chứa dữ liệu không đúng định dạng." });
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var purchase = await GetPurchaseDetailsAsync(id);
        return purchase == null ? NotFound() : View(purchase);
    }

    [HttpGet]
    public async Task<IActionResult> GetDetailsPartial(int id)
    {
        var purchase = await GetPurchaseDetailsAsync(id);
        return purchase == null ? NotFound() : PartialView("_PhieuNhapDetailPanel", purchase);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Approve(int id)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var purchase = await _context.Purchases.AsNoTracking()
            .Where(p => p.MaPN == id)
            .Select(p => new
            {
                p.TrangThai,
                ProductLines = p.Details.Where(detail => detail.MaSP.HasValue)
                    .Select(detail => new { ProductId = detail.MaSP!.Value, detail.SoLuong })
                    .ToList()
            })
            .FirstOrDefaultAsync();
        if (purchase == null) return NotFound();
        if (purchase.TrangThai != "Chờ duyệt")
        {
            TempData["Error"] = "Chỉ có thể duyệt phiếu đang chờ duyệt.";
            return RedirectToAction(nameof(Details), new { id });
        }

        foreach (var group in purchase.ProductLines.GroupBy(detail => detail.ProductId))
        {
            var quantity = checked((int)group.Sum(detail => detail.SoLuong));
            await _context.Products.Where(product => product.MaSP == group.Key)
                .ExecuteUpdateAsync(setters => setters.SetProperty(product => product.SoLuongTon, product => product.SoLuongTon + quantity));
        }

        if (!int.TryParse(User.FindFirstValue("AccountId"), out var approverId))
        {
            await transaction.RollbackAsync();
            return Forbid();
        }

        var approvedAt = DateTime.Now;
        var updated = await _context.Purchases
            .Where(p => p.MaPN == id && p.TrangThai == "Chờ duyệt")
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.TrangThai, "Đã duyệt")
                .SetProperty(p => p.NguoiDuyetId, approverId)
                .SetProperty(p => p.NguoiDuyet, User.Identity!.Name)
                .SetProperty(p => p.NgayDuyet, approvedAt));
        if (updated == 0)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = "Phiếu đã được xử lý bởi một người khác.";
            return RedirectToAction(nameof(Details), new { id });
        }
        await transaction.CommitAsync();
        TempData["Success"] = $"Đã duyệt phiếu nhập #{id} và cập nhật tồn kho.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Cancel(int id)
    {
        var updated = await _context.Purchases
            .Where(p => p.MaPN == id && p.TrangThai == "Chờ duyệt")
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.TrangThai, "Đã hủy"));
        if (updated == 0)
        {
            var exists = await _context.Purchases.AsNoTracking().AnyAsync(p => p.MaPN == id);
            if (!exists) return NotFound();
            TempData["Error"] = "Chỉ có thể hủy phiếu đang chờ duyệt.";
        }
        else
        {
            TempData["Success"] = $"Đã hủy phiếu nhập #{id}.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateCreateListsAsync()
    {
        ViewBag.Suppliers = await _context.Suppliers.AsNoTracking()
            .Where(supplier => supplier.TrangThai == true)
            .OrderBy(supplier => supplier.TenNCC)
            .Select(supplier => new SupplierOptionViewModel { MaNCC = supplier.MaNCC, TenNCC = supplier.TenNCC })
            .ToListAsync();
        ViewBag.Products = await _context.Products.AsNoTracking()
            .OrderBy(product => product.TenSP)
            .Select(product => new PurchaseProductOptionViewModel { MaSP = product.MaSP, TenSP = product.TenSP })
            .ToListAsync();

        var accountId = int.TryParse(User.FindFirstValue("AccountId"), out var id) ? id : 0;
        ViewBag.Creator = await _context.Accounts.AsNoTracking()
            .Where(account => account.MaTaiKhoan == accountId && account.TrangThai)
            .Select(account => new
            {
                account.HoTen,
                account.TenDangNhap,
                Role = account.MaVaiTro == 4 ? "Admin" : "Nhân viên"
            })
            .FirstOrDefaultAsync();
    }

    private static int FindExcelColumn(IReadOnlyDictionary<string, int> columns, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            if (columns.TryGetValue(alias, out var column))
                return column;
        }
        return 0;
    }

    private static string NormalizeExcelHeader(string value)
    {
        var decomposed = value.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsLetterOrDigit(character))
                builder.Append(char.ToLowerInvariant(character));
        }
        return builder.ToString();
    }

    private static bool TryReadExcelDecimal(IXLCell cell, out decimal value)
    {
        if (cell.DataType == XLDataType.Number)
        {
            try
            {
                value = Convert.ToDecimal(cell.GetValue<double>(), CultureInfo.InvariantCulture);
                return true;
            }
            catch (OverflowException)
            {
                value = 0;
                return false;
            }
        }

        var text = cell.GetString().Trim();
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value)
            || decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    private Task<PurchaseDetailsViewModel?> GetPurchaseDetailsAsync(int id)
    {
        return _context.Purchases
            .AsNoTracking()
            .Where(p => p.MaPN == id)
            .Select(p => new PurchaseDetailsViewModel
            {
                MaPN = p.MaPN,
                TenNCC = p.Supplier!.TenNCC,
                NguoiLap = p.NguoiLap,
                NguoiDuyet = p.NguoiDuyet,
                NgayNhap = p.NgayNhap,
                NgayDuyet = p.NgayDuyet,
                TongTien = p.TongTien,
                GhiChu = p.GhiChu,
                TrangThai = p.TrangThai,
                Details = p.Details.Select(detail => new PurchaseDetailsLineViewModel
                {
                    TenSanPham = detail.Product != null ? detail.Product.TenSP : detail.Ingredient!.TenNL,
                    SoLuong = detail.SoLuong,
                    DonGia = detail.DonGia,
                    ThanhTien = detail.ThanhTien
                }).ToList()
            })
            .FirstOrDefaultAsync();
    }

}