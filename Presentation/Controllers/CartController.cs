using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoffeeShop.Data;
using CoffeeShop.Data.Entities;
using CoffeeShop.Helpers;
using CoffeeShop.Business.ViewModels;
using CoffeeShop.Business.Services;

namespace CoffeeShop.Controllers
{
    public class CartController : Controller
    {
        private readonly CoffeeShopDbContext _context;
        private readonly PersistentCartStore _cartStore;
        private readonly PromotionPricingService _pricingService;

        public CartController(
            CoffeeShopDbContext context,
            PersistentCartStore cartStore,
            PromotionPricingService pricingService)
        {
            _context = context;
            _cartStore = cartStore;
            _pricingService = pricingService;
        }

        private const string LockedAccountMessage = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ admin để được hỗ trợ.";

        private bool IsLockedCustomerRequest() =>
            HttpContext.Items["LockedCustomerSignOut"] is true;

        private async Task<Customer?> FindCurrentCustomerAsync()
        {
            var username = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return null;
            return await _context.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.TaiKhoan == username && c.TrangThai);
        }

        private async Task RefreshDiscounts(CartViewModel cart)
        {
            var now = DateTime.Now;
            var customer = await FindCurrentCustomerAsync();
            var customerId = customer?.MaKH;
            var customerTier = customer?.HangTV;

            // Ô nhập mã chỉ hiển thị khi có voucher đổi điểm hoặc voucher admin cấp đang khả dụng
            cart.ShowVoucherInput = await _context.Vouchers.AsNoTracking().AnyAsync(v =>
                v.TrangThai
                && v.SoLuongDaDung < v.SoLuongToiDa
                && (!v.NgayKetThuc.HasValue || v.NgayKetThuc >= now)
                && (!customerId.HasValue || !v.CustomerAssignments.Any(target => target.MaKH == customerId.Value && target.IsUsed))
                && (v.IsRedeemableByPoints || v.AudienceType == "all"
                    || (customerId.HasValue && (v.MaKH == customerId.Value
                        || v.AudienceType == "tier" && v.AudienceTier == customerTier
                        || v.AudienceType == "selected" && v.CustomerAssignments.Any(target => target.MaKH == customerId.Value && !target.IsUsed)))));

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

            // Tính bước 1-3 trước để biết SubTotalAfterProductDiscount kiểm tra voucher
            var preVoucherPricing = _pricingService.Calculate(lineInputs, activePromos, activePromoProducts, null, now);

            Voucher? validVoucher = null;
            if (!string.IsNullOrWhiteSpace(cart.VoucherCode))
            {
                var code = cart.VoucherCode.Trim().ToUpperInvariant();
                var voucher = await _context.Vouchers.AsNoTracking()
                    .Include(v => v.PromotionProgram)
                    .Include(v => v.CustomerAssignments)
                    .FirstOrDefaultAsync(v => v.MaCode == code);
                var validation = _pricingService.ValidateVoucher(
                    voucher,
                    voucher?.PromotionProgram,
                    customer,
                    preVoucherPricing.SubTotalAfterProductDiscount,
                    now);
                if (validation.IsValid)
                {
                    validVoucher = voucher;
                }
                else
                {
                    cart.VoucherCode = null;
                }
            }

            var pricing = _pricingService.Calculate(lineInputs, activePromos, activePromoProducts, validVoucher, now);

            // Gán kết quả về CartViewModel
            cart.ProductDiscountAmount = pricing.ProductDiscountAmount;
            cart.AutomaticDiscountAmount = pricing.OrderThresholdDiscountAmount;
            cart.VoucherDiscountAmount = pricing.VoucherDiscountAmount;
            cart.SelectedProductDiscountMode = pricing.SelectedProductDiscountMode;
            cart.OrderThresholdPromotionName = pricing.OrderThresholdPromotionName;

            for (int idx = 0; idx < cart.Items.Count && idx < pricing.Lines.Count; idx++)
            {
                cart.Items[idx].ProductDiscountAmount = pricing.Lines[idx].DiscountAmount;
                cart.Items[idx].AppliedPromotionId = pricing.Lines[idx].PromotionId;
            }

            // Gợi ý ngưỡng giảm theo hóa đơn tiếp theo từ DB
            var nextThreshold = activePromos
                .Where(p => p.IsCurrentlyActive(now)
                    && string.Equals(p.DiscountType, "order_threshold", StringComparison.OrdinalIgnoreCase)
                    && p.MinOrderAmount > pricing.SubTotalAfterProductDiscount)
                .OrderBy(p => p.MinOrderAmount)
                .FirstOrDefault();

            cart.NextAutomaticDiscountThreshold = nextThreshold?.MinOrderAmount;
            cart.NextAutomaticDiscountAmount = nextThreshold != null
                ? Math.Max(0m, nextThreshold.DiscountValue - pricing.OrderThresholdDiscountAmount)
                : null;
        }

        public async Task<IActionResult> Index()
        {
            if (IsLockedCustomerRequest())
            {
                TempData["WarningMessage"] = LockedAccountMessage;
                return RedirectToAction("Contact", "Home");
            }

            var cart = await _cartStore.GetCartAsync();
            await RefreshDiscounts(cart);
            await _cartStore.SaveCartAsync(cart);
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(
            int productId,
            int variantId,
            List<int>? toppingIds,
            int quantity = 1,
            string? returnUrl = null)
        {
            var isAjaxRequest = string.Equals(
                Request.Headers["X-Requested-With"],
                "XMLHttpRequest",
                StringComparison.OrdinalIgnoreCase);
            returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index", "Shop");

            if (IsLockedCustomerRequest())
            {
                var contactUrl = Url.Action("Contact", "Home");
                if (!isAjaxRequest)
                {
                    TempData["WarningMessage"] = LockedAccountMessage;
                    return Redirect(contactUrl!);
                }

                return Json(new
                {
                    success = false,
                    message = LockedAccountMessage,
                    loginUrl = contactUrl
                });
            }

            if (User.Identity?.IsAuthenticated != true)
            {
                const string loginPrompt = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng.";
                var loginUrl = Url.Action("Login", "Account", new { returnUrl, message = loginPrompt });
                if (!isAjaxRequest)
                {
                    TempData["WarningMessage"] = loginPrompt;
                    return Redirect(loginUrl!);
                }

                return Json(new
                {
                    success = false,
                    message = loginPrompt,
                    loginUrl
                });
            }

            quantity = Math.Clamp(quantity, 1, 50);
            var product = await _context.Products.FirstOrDefaultAsync(p => p.MaSP == productId && p.TrangThai && p.SoLuongTon > 0 && p.MaLoaiSP != 9);
            var variant = await _context.ProductVariants.FirstOrDefaultAsync(v => v.MaBienThe == variantId && v.MaSP == productId && v.TrangThai);
            if (product == null || variant == null)
            {
                const string invalidProductMessage = "Sản phẩm hoặc biến thể không tồn tại hoặc đã hết hàng.";
                if (!isAjaxRequest)
                {
                    TempData["ErrorMessage"] = invalidProductMessage;
                    return RedirectToAction("Index", "Shop");
                }

                return Json(new { success = false, message = invalidProductMessage });
            }

            toppingIds = (toppingIds ?? new List<int>()).Distinct().ToList();
            var toppings = await _context.Products.AsNoTracking()
                .Where(p => toppingIds.Contains(p.MaSP) && p.TrangThai && p.SoLuongTon > 0 && p.MaLoaiSP == 9)
                .Select(product => new
                {
                    product.MaSP,
                    product.TenSP,
                    GiaBan = product.Variants.Where(variant => variant.TrangThai)
                        .OrderBy(variant => variant.MaBienThe)
                        .Select(variant => (decimal?)variant.GiaBan)
                        .FirstOrDefault()
                })
                .ToListAsync();
            if (toppings.Count != toppingIds.Count)
            {
                const string toppingFailureMessage = "Một topping đã chọn hiện không đủ số lượng trong kho.";
                if (!isAjaxRequest)
                {
                    TempData["ErrorMessage"] = toppingFailureMessage;
                    return RedirectToAction("Index", "Shop");
                }

                return Json(new { success = false, message = toppingFailureMessage });
            }
            var toppingPrice = toppings.Sum(top => top.GiaBan ?? 10000m);
            var cart = await _cartStore.GetCartAsync();
            var newItem = new CartItemViewModel
            {
                ProductId = product.MaSP, ProductName = product.TenSP, ProductImage = product.HinhAnh,
                VariantId = variant.MaBienThe, Size = variant.KichCo, BasePrice = variant.GiaBan,
                Quantity = quantity, SelectedToppingIds = toppingIds,
                SelectedToppingNames = toppings.Select(t => t.TenSP).ToList(), ToppingPrice = toppingPrice
            };
            var existingItem = cart.Items.FirstOrDefault(i => i.ItemKey == newItem.ItemKey);
            if (existingItem != null) existingItem.Quantity += newItem.Quantity;
            else cart.Items.Add(newItem);
            await RefreshDiscounts(cart);
            await _cartStore.SaveCartAsync(cart);
            var message = $"Đã thêm {product.TenSP} vào giỏ hàng!";
            if (!isAjaxRequest)
            {
                TempData["SuccessMessage"] = "Đã thêm món vào giỏ hàng thành công!";
                return RedirectToAction("Index", "Shop");
            }

            return Json(new
            {
                success = true,
                message,
                cartCount = cart.Items.Sum(item => item.Quantity),
                cartTotal = cart.GrandTotal
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(string itemKey, int quantity)
        {
            if (IsLockedCustomerRequest())
            {
                return Json(new
                {
                    success = false,
                    message = LockedAccountMessage,
                    loginUrl = Url.Action("Contact", "Home")
                });
            }

            var cart = await _cartStore.GetCartAsync();
            var item = cart.Items.FirstOrDefault(i => i.ItemKey == itemKey);
            if (item != null)
            {
                if (quantity <= 0) cart.Items.Remove(item);
                else item.Quantity = quantity;
            }
            await RefreshDiscounts(cart);
            await _cartStore.SaveCartAsync(cart);
            return Json(new
            {
                success = true,
                cartCount = cart.Items.Sum(cartItem => cartItem.Quantity),
                subTotal = cart.SubTotal,
                productDiscount = cart.ProductDiscountAmount,
                automaticDiscount = cart.AutomaticDiscountAmount,
                nextDiscountThreshold = cart.NextAutomaticDiscountThreshold,
                nextDiscountAmount = cart.NextAutomaticDiscountAmount,
                voucherDiscount = cart.VoucherDiscountAmount,
                discount = cart.DiscountAmount,
                grandTotal = cart.GrandTotal,
                itemTotal = item?.TotalPrice ?? 0,
                itemDiscount = item?.ProductDiscountAmount ?? 0,
                itemFinalUnitPrice = item != null && item.Quantity > 0
                    ? item.FinalLinePrice / item.Quantity
                    : 0,
                itemFinalTotal = item?.FinalLinePrice ?? 0,
                itemUnitPrice = item?.UnitPrice ?? 0,
                voucherCode = cart.VoucherCode
            });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveItem(string itemKey)
        {
            if (IsLockedCustomerRequest())
            {
                TempData["WarningMessage"] = LockedAccountMessage;
                return RedirectToAction("Contact", "Home");
            }

            var cart = await _cartStore.GetCartAsync();
            var item = cart.Items.FirstOrDefault(i => i.ItemKey == itemKey);
            if (item != null) cart.Items.Remove(item);
            await RefreshDiscounts(cart);
            await _cartStore.SaveCartAsync(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ApplyVoucher(string? code, decimal subTotal = 0, string? voucherCode = null)
        {
            if (IsLockedCustomerRequest())
            {
                return Json(new
                {
                    success = false,
                    message = LockedAccountMessage,
                    loginUrl = Url.Action("Contact", "Home")
                });
            }

            var cart = await _cartStore.GetCartAsync();
            var submittedCode = string.IsNullOrWhiteSpace(code) ? voucherCode : code;
            if (string.IsNullOrWhiteSpace(submittedCode))
            {
                cart.VoucherCode = null;
                await RefreshDiscounts(cart);
                await _cartStore.SaveCartAsync(cart);
                return Json(new
                {
                    success = false,
                    message = "Vui lòng nhập mã giảm giá.",
                    productDiscount = cart.ProductDiscountAmount,
                    automaticDiscount = cart.AutomaticDiscountAmount,
                    voucherDiscount = cart.VoucherDiscountAmount,
                    discount = cart.DiscountAmount,
                    grandTotal = cart.GrandTotal
                });
            }

            var now = DateTime.Now;
            var normalizedCode = submittedCode.Trim().ToUpperInvariant();
            var voucher = await _context.Vouchers.AsNoTracking()
                .Include(v => v.PromotionProgram)
                .Include(v => v.CustomerAssignments)
                .FirstOrDefaultAsync(v => v.MaCode == normalizedCode);
            var customer = await FindCurrentCustomerAsync();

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
            var prePricing = _pricingService.Calculate(lineInputs, activePromos, activePromoProducts, null, now);

            var validation = _pricingService.ValidateVoucher(
                voucher,
                voucher?.PromotionProgram,
                customer,
                prePricing.SubTotalAfterProductDiscount,
                now);

            if (!validation.IsValid)
            {
                cart.VoucherCode = null;
                await RefreshDiscounts(cart);
                await _cartStore.SaveCartAsync(cart);
                return Json(new
                {
                    success = false,
                    message = validation.ErrorMessage,
                    productDiscount = cart.ProductDiscountAmount,
                    automaticDiscount = cart.AutomaticDiscountAmount,
                    voucherDiscount = cart.VoucherDiscountAmount,
                    discount = cart.DiscountAmount,
                    grandTotal = cart.GrandTotal,
                    voucherCode = cart.VoucherCode
                });
            }

            cart.VoucherCode = voucher!.MaCode;
            await RefreshDiscounts(cart);
            await _cartStore.SaveCartAsync(cart);
            var usageTypeMsg = voucher.IsSingleUse
                ? " (Dùng 1 lần)"
                : $" (Còn {voucher.SoLuongToiDa - voucher.SoLuongDaDung} lượt dùng)";
            return Json(new
            {
                success = true,
                discountAmount = cart.VoucherDiscountAmount,
                finalTotal = cart.GrandTotal,
                message = $"Đã áp dụng {voucher.MaCode}{usageTypeMsg}{(string.IsNullOrWhiteSpace(voucher.TenChuongTrinh) ? "" : $" - {voucher.TenChuongTrinh}")}.",
                productDiscount = cart.ProductDiscountAmount,
                automaticDiscount = cart.AutomaticDiscountAmount,
                voucherDiscount = cart.VoucherDiscountAmount,
                discount = cart.DiscountAmount,
                grandTotal = cart.GrandTotal,
                voucherCode = cart.VoucherCode
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetCartCount()
        {
            var cart = await _cartStore.GetCartAsync();
            return Json(new { count = cart.Items.Sum(item => item.Quantity) });
        }
    }
}