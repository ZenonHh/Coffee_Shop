using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoffeeShop.Data;
using CoffeeShop.Helpers;
using CoffeeShop.Data.Entities;
using CoffeeShop.Business.ViewModels;
using CoffeeShop.Business.Services;

namespace CoffeeShop.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly CoffeeShopDbContext _context;
        private readonly PersistentCartStore _cartStore;
        private readonly PromotionPricingService _pricingService;
        private readonly ILogger<CheckoutController> _logger;

        public CheckoutController(
            CoffeeShopDbContext context,
            PersistentCartStore cartStore,
            PromotionPricingService pricingService,
            ILogger<CheckoutController> logger)
        {
            _context = context;
            _cartStore = cartStore;
            _pricingService = pricingService;
            _logger = logger;
        }

        private async Task<PricingCalculationResult> ApplyPricingToCartAsync(CartViewModel cart, Customer? customer, Voucher? voucher, DateTime now)
        {
            var activePromos = await _context.PromotionPrograms.AsNoTracking()
                .Where(p => p.TrangThai && p.Status == "active")
                .ToListAsync();
            var activePromoProducts = await _context.PromotionProducts.AsNoTracking()
                .Where(pp => pp.TrangThai)
                .ToListAsync();

            var lineInputs = cart.Items.Select(i => new PricingCartLineInput
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity
            }).ToList();

            var pricing = _pricingService.Calculate(lineInputs, activePromos, activePromoProducts, voucher, now);
            cart.ProductDiscountAmount = pricing.ProductDiscountAmount;
            cart.AutomaticDiscountAmount = pricing.OrderThresholdDiscountAmount;
            cart.VoucherDiscountAmount = pricing.VoucherDiscountAmount;
            cart.SelectedProductDiscountMode = pricing.SelectedProductDiscountMode;
            cart.OrderThresholdPromotionName = pricing.OrderThresholdPromotionName;

            for (int i = 0; i < cart.Items.Count && i < pricing.Lines.Count; i++)
            {
                cart.Items[i].ProductDiscountAmount = pricing.Lines[i].DiscountAmount;
                cart.Items[i].AppliedPromotionId = pricing.Lines[i].PromotionId;
            }

            return pricing;
        }

        private const string LockedAccountMessage = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ admin để được hỗ trợ.";

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            if (HttpContext.Items["LockedCustomerSignOut"] is true)
            {
                TempData["WarningMessage"] = LockedAccountMessage;
                return RedirectToAction("Contact", "Home");
            }

            if (User.Identity?.IsAuthenticated != true)
            {
                TempData["WarningMessage"] = "Vui lòng đăng nhập để tiếp tục thanh toán.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Index)) });
            }

            Customer? customer = await FindCurrentCustomerAsync(tracking: false, cancellationToken);
            if (customer == null || !customer.TrangThai)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["WarningMessage"] = LockedAccountMessage;
                return RedirectToAction("Contact", "Home");
            }

            var cart = await _cartStore.GetCartAsync();
            if (!cart.Items.Any())
            {
                return RedirectToAction("Index", "Shop");
            }

            Voucher? voucher = null;
            var now = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(cart.VoucherCode))
            {
                var code = cart.VoucherCode.Trim().ToUpperInvariant();
                var candidate = await _context.Vouchers.AsNoTracking()
                    .Include(v => v.PromotionProgram)
                    .Include(v => v.CustomerAssignments)
                    .FirstOrDefaultAsync(v => v.MaCode == code, cancellationToken);
                var prePricing = await ApplyPricingToCartAsync(cart, customer, null, now);
                var validation = _pricingService.ValidateVoucher(candidate, candidate?.PromotionProgram, customer, prePricing.SubTotalAfterProductDiscount, now);
                if (validation.IsValid) voucher = candidate;
                else cart.VoucherCode = null;
            }

            await ApplyPricingToCartAsync(cart, customer, voucher, now);

            var viewModel = new CheckoutViewModel
            {
                Cart = cart,
                VoucherCode = cart.VoucherCode
            };

            if (customer != null)
            {
                viewModel.FullName = customer.HoTen;
                viewModel.Phone = customer.Sdt;
                viewModel.Email = customer.Email;
                viewModel.DeliveryAddress = customer.DiaChi ?? string.Empty;
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(
            CheckoutViewModel model, CancellationToken cancellationToken)
        {
            if (HttpContext.Items["LockedCustomerSignOut"] is true)
            {
                TempData["WarningMessage"] = LockedAccountMessage;
                return RedirectToAction("Contact", "Home");
            }

            if (User.Identity?.IsAuthenticated != true)
            {
                TempData["WarningMessage"] = "Vui lòng đăng nhập để đặt hàng.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Index)) });
            }

            var activeCustomer = await FindCurrentCustomerAsync(tracking: true, cancellationToken);
            if (activeCustomer == null || !activeCustomer.TrangThai)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["WarningMessage"] = LockedAccountMessage;
                return RedirectToAction("Contact", "Home");
            }

            var cart = await _cartStore.GetCartAsync();
            if (!cart.Items.Any())
            {
                ModelState.AddModelError(string.Empty, "Giỏ hàng của bạn đang trống.");
                model.Cart = cart;
                return View("Index", model);
            }

            model.FullName = model.FullName?.Trim() ?? string.Empty;
            model.Phone = model.Phone?.Trim() ?? string.Empty;
            model.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
            model.DeliveryAddress = model.DeliveryAddress?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(model.FullName))
                ModelState.AddModelError(nameof(model.FullName), "Vui lòng nhập họ tên người nhận.");
            if (!Regex.IsMatch(model.Phone, @"^[0-9]{10}$"))
                ModelState.AddModelError(nameof(model.Phone), "Số điện thoại phải gồm đúng 10 chữ số.");
            if (!string.IsNullOrWhiteSpace(model.Email)
                && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(model.Email))
                ModelState.AddModelError(nameof(model.Email), "Email không hợp lệ.");
            if (string.IsNullOrWhiteSpace(model.DeliveryAddress))
                ModelState.AddModelError(nameof(model.DeliveryAddress), "Vui lòng nhập địa chỉ nhận hàng.");
            if (!ModelState.IsValid)
            {
                model.Cart = cart;
                return View("Index", model);
            }

            if (model.PaymentMethod is not ("COD" or "Transfer"))
            {
                ModelState.AddModelError(nameof(model.PaymentMethod), "Phương thức thanh toán không hợp lệ.");
                model.Cart = cart;
                return View("Index", model);
            }

            var now = DateTime.Now;
            Customer? customerForOrder = activeCustomer;
            var customerId = customerForOrder.MaKH;

            // Tính bước 1-3 trước để lấy SubTotalAfterProductDiscount kiểm tra điều kiện voucher
            var prePricing = await ApplyPricingToCartAsync(cart, customerForOrder, null, now);

            Voucher? voucher = null;
            if (!string.IsNullOrWhiteSpace(cart.VoucherCode))
            {
                var code = cart.VoucherCode.Trim().ToUpperInvariant();
                voucher = await _context.Vouchers
                    .Include(v => v.PromotionProgram)
                    .Include(v => v.CustomerAssignments)
                    .FirstOrDefaultAsync(v => v.MaCode == code, cancellationToken);
                var validation = _pricingService.ValidateVoucher(
                    voucher,
                    voucher?.PromotionProgram,
                    customerForOrder,
                    prePricing.SubTotalAfterProductDiscount,
                    now);
                if (!validation.IsValid)
                {
                    ModelState.AddModelError(string.Empty, validation.ErrorMessage);
                    model.Cart = cart;
                    return View("Index", model);
                }
            }

            var pricing = await ApplyPricingToCartAsync(cart, customerForOrder, voucher, now);

            var order = new Order();
            await using var transaction = await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, cancellationToken);
            try
            {
                foreach (var item in cart.Items)
                {
                    var validItem = await _context.Products.AnyAsync(product => product.MaSP == item.ProductId
                        && product.TrangThai && product.MaLoaiSP != 9
                        && product.Variants.Any(variant => variant.MaBienThe == item.VariantId && variant.TrangThai));
                    if (!validItem)
                    {
                        await transaction.RollbackAsync();
                        ModelState.AddModelError(string.Empty, $"Món {item.ProductName} không còn khả dụng. Vui lòng cập nhật giỏ hàng.");
                        model.Cart = cart;
                        return View("Index", model);
                    }
                }

                var toppingIds = cart.Items.SelectMany(item => item.SelectedToppingIds).Distinct().ToList();
                var validToppingCount = await _context.Products.CountAsync(product => toppingIds.Contains(product.MaSP)
                    && product.TrangThai && product.MaLoaiSP == 9);
                if (validToppingCount != toppingIds.Count)
                {
                    await transaction.RollbackAsync();
                    ModelState.AddModelError(string.Empty, "Một topping đã chọn không còn khả dụng. Vui lòng cập nhật giỏ hàng.");
                    model.Cart = cart;
                    return View("Index", model);
                }

                foreach (var requirement in GetStockRequirements(cart))
                {
                    var affected = await _context.Products
                        .Where(p => p.MaSP == requirement.Key && p.TrangThai && p.SoLuongTon >= requirement.Value)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.SoLuongTon, p => p.SoLuongTon - requirement.Value));
                    if (affected == 0)
                    {
                        await transaction.RollbackAsync();
                        var productName = await _context.Products.Where(p => p.MaSP == requirement.Key).Select(p => p.TenSP).FirstOrDefaultAsync() ?? "Sản phẩm";
                        ModelState.AddModelError(string.Empty, $"Món {productName} hiện không đủ số lượng trong kho.");
                        model.Cart = cart;
                        return View("Index", model);
                    }
                }

                if (voucher != null)
                {
                    // Cập nhật used_count nguyên tử để tránh race condition khi 2 khách dùng cùng lúc
                    var currentTime = DateTime.Now;
                    var affected = await _context.Vouchers
                        .Where(v => v.MaVoucher == voucher.MaVoucher && v.TrangThai && v.SoLuongDaDung < v.SoLuongToiDa
                            && (!v.NgayBatDau.HasValue || v.NgayBatDau <= currentTime)
                            && (!v.NgayKetThuc.HasValue || v.NgayKetThuc >= currentTime))
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(v => v.SoLuongDaDung, v => v.SoLuongDaDung + 1)
                            .SetProperty(v => v.TrangThai, v => v.SoLuongDaDung + 1 >= v.SoLuongToiDa ? false : v.TrangThai), cancellationToken);
                    if (affected == 0)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        var msg = voucher.IsSingleUse
                            ? "Voucher dùng 1 lần vừa được sử dụng ở đơn hàng khác. Vui lòng kiểm tra lại đơn hàng."
                            : "Voucher vừa hết lượt sử dụng. Vui lòng kiểm tra lại đơn hàng.";
                        ModelState.AddModelError(string.Empty, msg);
                        model.Cart = cart;
                        return View("Index", model);
                    }

                    if (customerForOrder != null)
                    {
                        var customerUseRecorded = await _context.VoucherCustomers
                            .Where(target => target.MaVoucher == voucher.MaVoucher
                                && target.MaKH == customerForOrder.MaKH
                                && !target.IsUsed)
                            .ExecuteUpdateAsync(setters => setters
                                .SetProperty(target => target.IsUsed, true)
                                .SetProperty(target => target.UsedAt, currentTime), cancellationToken);

                        if (customerUseRecorded == 0)
                        {
                            var existingUse = await _context.VoucherCustomers
                                .AnyAsync(target => target.MaVoucher == voucher.MaVoucher
                                    && target.MaKH == customerForOrder.MaKH, cancellationToken);
                            if (existingUse)
                            {
                                await transaction.RollbackAsync(cancellationToken);
                                ModelState.AddModelError(string.Empty, "Bạn đã sử dụng voucher này.");
                                model.Cart = cart;
                                return View("Index", model);
                            }

                            _context.VoucherCustomers.Add(new VoucherCustomer
                            {
                                MaVoucher = voucher.MaVoucher,
                                MaKH = customerForOrder.MaKH,
                                IsUsed = true,
                                UsedAt = currentTime
                            });
                        }
                    }

                    // Nếu là voucher đổi điểm trực tiếp (chưa gắn MaKH): trừ điểm nguyên tử lúc đặt hàng
                    if (voucher.IsRedeemableByPoints && !voucher.MaKH.HasValue && voucher.PointsCost > 0 && customerForOrder != null)
                    {
                        var pointsUpdated = await _context.Customers
                            .Where(c => c.MaKH == customerForOrder.MaKH && c.DiemTichLuy >= voucher.PointsCost)
                            .ExecuteUpdateAsync(s => s.SetProperty(c => c.DiemTichLuy, c => c.DiemTichLuy - voucher.PointsCost), cancellationToken);
                        if (pointsUpdated == 0)
                        {
                            await transaction.RollbackAsync(cancellationToken);
                            ModelState.AddModelError(string.Empty, $"Bạn không đủ {voucher.PointsCost} điểm để sử dụng voucher này.");
                            model.Cart = cart;
                            return View("Index", model);
                        }
                        _context.PointHistories.Add(new PointHistory
                        {
                            MaKH = customerForOrder.MaKH,
                            DiemThayDoi = -voucher.PointsCost,
                            LyDo = $"Dùng voucher đổi điểm {voucher.MaCode}",
                            NgayThucHien = DateTime.Now
                        });
                    }
                }

                var isPaid = model.PaymentMethod == "Transfer";
                order.MaKH = customerId;
                order.MaVoucher = voucher?.MaVoucher;
                order.MaCTKM = pricing.OrderThresholdPromotionId ?? pricing.Lines.FirstOrDefault(l => l.PromotionId.HasValue)?.PromotionId;
                order.LoaiDonHang = "Giao hàng";
                order.TamTinh = (int)pricing.OriginalSubTotal;
                order.TienGiamGia = pricing.TotalDiscountAmount;
                order.PhiGiao = (int)cart.ShippingFee;
                order.TongTien = pricing.GrandTotal;
                order.TrangThai = OrderStatuses.WaitingForConfirmation;
                order.PhuongThucThanhToan = isPaid ? "Chuyển khoản (Đã thanh toán)" : "COD";
                order.NguoiXuLy = "Khách hàng đặt hàng trực tuyến";
                order.NgayTao = DateTime.Now;
                order.NgayCapNhat = DateTime.Now;
                order.HoTenNguoiNhan = model.FullName;
                order.SdtNguoiNhan = model.Phone;
                order.DiaChiGiao = model.DeliveryAddress;
                order.GhiChu = model.Note;
                order.StatusHistory.Add(new OrderStatusHistory
                {
                    TrangThai = order.TrangThai,
                    ThoiGian = order.NgayCapNhat.Value,
                    NguoiXuLy = order.NguoiXuLy
                });

                _context.Orders.Add(order);
                await _context.SaveChangesAsync(cancellationToken);

                // Lưu snapshot giá (OriginalPrice, DiscountAmount, FinalPrice, PromotionId, VoucherId) vào từng dòng hóa đơn
                var orderDetails = cart.Items.Select((item, idx) =>
                {
                    var snap = idx < pricing.Lines.Count ? pricing.Lines[idx] : null;
                    return new OrderDetail
                    {
                        MaHD = order.MaHD,
                        MaSP = item.ProductId,
                        MaBienThe = item.VariantId,
                        SoLuong = item.Quantity,
                        GiaBan = item.BasePrice,
                        TienTopping = (int)item.ToppingPrice,
                        OriginalPrice = snap?.OriginalPrice ?? item.TotalPrice,
                        DiscountAmount = snap?.DiscountAmount ?? 0m,
                        FinalPrice = snap?.FinalPrice ?? item.TotalPrice,
                        PromotionId = snap?.PromotionId,
                        VoucherId = snap?.VoucherId,
                        ThanhTien = snap?.FinalPrice ?? item.TotalPrice
                    };
                }).ToList();
                _context.OrderDetails.AddRange(orderDetails);
                await _context.SaveChangesAsync(cancellationToken);

                foreach (var (item, orderDetail) in cart.Items.Zip(orderDetails))
                {
                    foreach (var toppingId in item.SelectedToppingIds.Distinct())
                    {
                        var toppingPrice = await _context.Products
                            .Where(p => p.MaSP == toppingId)
                            .Select(p => p.Variants.OrderBy(v => v.MaBienThe).Select(v => (decimal?)v.GiaBan).FirstOrDefault())
                            .FirstOrDefaultAsync() ?? 10000m;
                        _context.OrderDetailToppings.Add(new OrderDetailTopping
                        {
                            MaCTHD = orderDetail.MaCTHD,
                            MaSP = toppingId,
                            GiaBan = (int)toppingPrice
                        });
                    }
                }

                if (customerForOrder is not null)
                {
                    if (model.SaveCustomerInfo)
                    {
                        customerForOrder.HoTen = model.FullName;
                        customerForOrder.Sdt = model.Phone;
                        customerForOrder.Email = model.Email;
                        customerForOrder.DiaChi = model.DeliveryAddress;
                        var account = await _context.Accounts.FirstOrDefaultAsync(
                            item => item.TenDangNhap == customerForOrder.TaiKhoan, cancellationToken);
                        if (account is not null)
                            account.HoTen = model.FullName;
                    }

                    // Tích điểm ngay khi khách hàng đặt hàng thành công (1 điểm cho mỗi 10.000đ)
                    var pointsEarned = (int)(order.TongTien / 10000m);
                    if (pointsEarned > 0)
                    {
                        customerForOrder.DiemTichLuy += pointsEarned;
                        if (customerForOrder.DiemTichLuy >= 500) customerForOrder.HangTV = "Kim Cương";
                        else if (customerForOrder.DiemTichLuy >= 200) customerForOrder.HangTV = "Vàng";
                        else if (customerForOrder.DiemTichLuy >= 50) customerForOrder.HangTV = "Bạc";

                        _context.PointHistories.Add(new PointHistory
                        {
                            MaKH = customerForOrder.MaKH,
                            MaHD = order.MaHD,
                            DiemThayDoi = pointsEarned,
                            LyDo = $"Tích điểm đơn hàng #{order.MaHD}",
                            NgayThucHien = DateTime.Now
                        });
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to place checkout order for customer {CustomerId}.", customerId);
                await transaction.RollbackAsync(cancellationToken);
                ModelState.AddModelError(string.Empty, "Có lỗi xảy ra trong quá trình xử lý đơn hàng. Vui lòng thử lại hoặc liên hệ hỗ trợ.");
                model.Cart = cart;
                return View("Index", model);
            }

            await _cartStore.ClearCartAsync();
            return RedirectToAction(nameof(Success), new { id = order.MaHD });
        }

        private async Task<Customer?> FindCurrentCustomerAsync(bool tracking, CancellationToken cancellationToken)
        {
            IQueryable<Customer> query = _context.Customers;
            if (!tracking)
                query = query.AsNoTracking();

            if (int.TryParse(User.FindFirstValue("CustomerId"), out var customerId) && customerId > 0)
                return await query.FirstOrDefaultAsync(item => item.MaKH == customerId, cancellationToken);

            var username = User.Identity?.Name;
            return string.IsNullOrWhiteSpace(username)
                ? null
                : await query.FirstOrDefaultAsync(item => item.TaiKhoan == username, cancellationToken);
        }

        private static bool IsPersonalVoucher(string? campaignName) =>
            campaignName?.StartsWith("Đổi điểm thưởng", StringComparison.OrdinalIgnoreCase) == true;

        private static Dictionary<int, int> GetStockRequirements(CartViewModel cart)
        {
            var requirements = new Dictionary<int, int>();
            foreach (var item in cart.Items)
            {
                requirements[item.ProductId] = requirements.GetValueOrDefault(item.ProductId) + item.Quantity;
                foreach (var toppingId in item.SelectedToppingIds.Distinct())
                    requirements[toppingId] = requirements.GetValueOrDefault(toppingId) + item.Quantity;
            }
            return requirements;
        }

        public async Task<IActionResult> Success(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Variant)
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Toppings)
                .ThenInclude(odt => odt.ToppingProduct)
                .FirstOrDefaultAsync(o => o.MaHD == id);

            if (order == null)
            {
                return RedirectToAction("Index", "Shop");
            }

            return View(order);
        }
    }
}
