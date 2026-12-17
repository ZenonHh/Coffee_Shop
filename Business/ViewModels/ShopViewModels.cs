using CoffeeShop.Data.Entities;

namespace CoffeeShop.Business.ViewModels
{
    public class HomeViewModel
    {
        public List<ShopProductCardViewModel> StorefrontDiscountProducts { get; set; } = new();
        public List<ShopProductCardViewModel> FeaturedProducts { get; set; } = new();
        public List<ShopCategoryViewModel> Categories { get; set; } = new();
        public List<ProductReviewViewModel> CustomerReviews { get; set; } = new();
        public int TotalProducts { get; set; }
        public int TotalOrders { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalReviews { get; set; }
    }

    public class HomeCategoryViewModel
    {
        public string TenLoaiSP { get; set; } = string.Empty;
        public List<ShopProductCardViewModel> Products { get; set; } = new();
    }

    public class ShopViewModel
    {
        public List<ShopCategoryViewModel> Categories { get; set; } = new();
        public List<ShopProductCardViewModel> Products { get; set; } = new();
        public int? SelectedCategoryId { get; set; }
        public List<int> SelectedCategoryIds { get; set; } = new();
        public string? Keyword { get; set; }
        public string SearchOperator { get; set; } = "and";
        public string SortOrder { get; set; } = "name-asc";
        public string? PriceRange { get; set; }
        public List<string> Sizes { get; set; } = new();
        public bool HasTopping { get; set; }
        public int? MinimumRating { get; set; }
        public string? SearchError { get; set; }
    }

    public class ShopCategoryViewModel
    {
        public int MaLoaiSP { get; set; }
        public string TenLoaiSP { get; set; } = string.Empty;
    }

    public class ShopProductCardViewModel
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; } = string.Empty;
        public string? HinhAnh { get; set; }
        public string TenLoaiSP { get; set; } = string.Empty;
        public decimal? GiaBan { get; set; }
        public int? LoaiGiamGia { get; set; }
        public decimal? GiaTriGiam { get; set; }
        public bool CoKhuyenMai { get; set; }

        public decimal? GiaSauGiam
        {
            get
            {
                if (!CoKhuyenMai || !GiaBan.HasValue || !GiaTriGiam.HasValue)
                {
                    return GiaBan;
                }

                return LoaiGiamGia switch
                {
                    1 => Math.Max(0m, Math.Round(GiaBan.Value * (100m - GiaTriGiam.Value) / 100m, 0)),
                    2 => Math.Max(0m, GiaBan.Value - GiaTriGiam.Value),
                    3 => Math.Max(0m, Math.Min(GiaBan.Value, GiaTriGiam.Value)),
                    _ => GiaBan
                };
            }
        }

        public string? PromotionBadgeText
        {
            get
            {
                if (!CoKhuyenMai || !GiaTriGiam.HasValue) return null;
                return LoaiGiamGia switch
                {
                    1 => $"-{GiaTriGiam.Value:N0}%",
                    2 => $"-{GiaTriGiam.Value:N0}đ",
                    3 => GiaTriGiam.Value % 1000m == 0m
                        ? $"Đồng giá {(GiaTriGiam.Value / 1000m):N0}K"
                        : $"Đồng giá {GiaTriGiam.Value:N0}đ",
                    _ => null
                };
            }
        }

        public int? SelectedVariantId { get; set; }
        public List<ProductVariantOptionViewModel> Variants { get; set; } = new();
        public int SoLuongTon { get; set; }
        public int SoLuongDaBan { get; set; }
        public double? DiemDanhGia { get; set; }
    }

    public class ProductDetailViewModel
    {
        public ProductDetailProductViewModel Product { get; set; } = new();
        public List<ProductVariantOptionViewModel> Variants { get; set; } = new();
        public List<ToppingOptionViewModel> AvailableToppings { get; set; } = new();
        public List<ShopProductCardViewModel> RelatedProducts { get; set; } = new();
        public List<ProductReviewViewModel> Reviews { get; set; } = new();
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
    }

    public class ProductDetailProductViewModel
    {
        public int MaSP { get; set; }
        public int MaLoaiSP { get; set; }
        public string TenSP { get; set; } = string.Empty;
        public string? HinhAnh { get; set; }
        public string TenLoaiSP { get; set; } = string.Empty;
        public int SoLuongTon { get; set; }
        public bool CoKhuyenMai { get; set; }
        public int? LoaiGiamGia { get; set; }
        public decimal? GiaTriGiam { get; set; }

        public decimal GetGiaSauGiam(decimal giaBan)
        {
            if (!CoKhuyenMai || !GiaTriGiam.HasValue)
            {
                return giaBan;
            }

            return LoaiGiamGia switch
            {
                1 => Math.Max(0m, Math.Round(giaBan * (100m - GiaTriGiam.Value) / 100m, 0)),
                2 => Math.Max(0m, giaBan - GiaTriGiam.Value),
                3 => Math.Max(0m, Math.Min(giaBan, GiaTriGiam.Value)),
                _ => giaBan
            };
        }
    }

    public class ProductVariantOptionViewModel
    {
        public int MaBienThe { get; set; }
        public string KichCo { get; set; } = string.Empty;
        public decimal GiaBan { get; set; }
    }

    public class ToppingOptionViewModel
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; } = string.Empty;
        public decimal GiaBan { get; set; }
    }

    public class ProductReviewViewModel
    {
        public string CustomerName { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public int? DanhGia { get; set; }
        public DateTime NgayGui { get; set; }
        public string? PhanHoiQuanTri { get; set; }
    }

    public class CartItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductImage { get; set; }
        public int VariantId { get; set; }
        public string Size { get; set; } = string.Empty;
        public decimal BasePrice { get; set; }
        public int Quantity { get; set; } = 1;
        public List<int> SelectedToppingIds { get; set; } = new();
        public List<string> SelectedToppingNames { get; set; } = new();
        public decimal ToppingPrice { get; set; }

        // Snapshot từ PromotionPricingService
        public decimal ProductDiscountAmount { get; set; }
        public int? AppliedPromotionId { get; set; }

        public decimal UnitPrice => BasePrice + ToppingPrice;
        public decimal TotalPrice => UnitPrice * Quantity;
        public decimal FinalLinePrice => Math.Max(0m, TotalPrice - ProductDiscountAmount);
        public string ItemKey => $"{ProductId}_{VariantId}_{string.Join("-", SelectedToppingIds.OrderBy(x => x))}";
    }

    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = new();
        public decimal SubTotal => Items.Sum(i => i.TotalPrice);
        public decimal ShippingFee { get; set; } = 0;

        // 3 khoản giảm tách biệt theo đúng quy tắc
        public decimal ProductDiscountAmount { get; set; } = 0;
        public decimal AutomaticDiscountAmount { get; set; } = 0; // order_threshold
        public decimal VoucherDiscountAmount { get; set; } = 0;

        public string? SelectedProductDiscountMode { get; set; }
        public string? SelectedDiscountLabel { get; set; }
        public string? OrderThresholdPromotionName { get; set; }

        public decimal DiscountAmount => ProductDiscountAmount + AutomaticDiscountAmount + VoucherDiscountAmount;
        public string? VoucherCode { get; set; }
        public decimal GrandTotal => Math.Max(0, SubTotal + ShippingFee - DiscountAmount);
        public decimal? NextAutomaticDiscountThreshold { get; set; }
        public decimal? NextAutomaticDiscountAmount { get; set; }
        public CartDiscountSuggestionViewModel? BestDiscountSuggestion { get; set; }
    }

    public class CartDiscountSuggestionViewModel
    {
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal Threshold { get; set; }
        public decimal AmountToAdd { get; set; }
        public decimal DiscountAmount { get; set; }
        public string? VoucherCode { get; set; }
    }

    public class CheckoutViewModel
    {
        public CartViewModel Cart { get; set; } = new();
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public bool SaveCustomerInfo { get; set; }
        public string? Note { get; set; }
        public string PaymentMethod { get; set; } = "COD";
        public string? VoucherCode { get; set; }
    }
}
