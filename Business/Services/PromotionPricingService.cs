using CoffeeShop.Data.Entities;

namespace CoffeeShop.Business.Services
{
    public class PricingCartLineInput
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }

    public class PricingLineSnapshot
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal OriginalPrice { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalPrice { get; set; }
        public int? PromotionId { get; set; }
        public int? VoucherId { get; set; }
        public string? AppliedDiscountType { get; set; }
    }

    public class PricingCalculationResult
    {
        public decimal OriginalSubTotal { get; set; }
        public decimal ProductDiscountAmount { get; set; }
        public decimal SubTotalAfterProductDiscount { get; set; }
        public decimal OrderThresholdDiscountAmount { get; set; }
        public int? OrderThresholdPromotionId { get; set; }
        public string? OrderThresholdPromotionName { get; set; }
        public decimal VoucherDiscountAmount { get; set; }
        public int? AppliedVoucherId { get; set; }
        public string? AppliedVoucherCode { get; set; }
        public string? SelectedProductDiscountMode { get; set; } // "percent" | "fixed" | null
        public string? SelectedDiscountSource { get; set; } // "product" | "order" | "voucher" | null
        public string? SelectedDiscountLabel { get; set; }
        public int? SelectedPromotionProgramId { get; set; }
        public decimal TotalDiscountAmount => ProductDiscountAmount + OrderThresholdDiscountAmount + VoucherDiscountAmount;
        public decimal GrandTotal => Math.Max(0m, OriginalSubTotal - TotalDiscountAmount);
        public List<PricingLineSnapshot> Lines { get; set; } = new();
    }

    public enum VoucherValidationStatus
    {
        Valid,
        NotFound,
        InactiveProgram,
        NotStarted,
        Expired,
        AlreadyUsedSingle,
        AlreadyUsedByCustomer,
        AudienceRequired,
        MaxUsesReached,
        NotOwner,
        LoginRequiredForPoints,
        InsufficientPoints,
        MinOrderNotMet
    }

    public class VoucherValidationResult
    {
        public bool IsValid => Status == VoucherValidationStatus.Valid;
        public VoucherValidationStatus Status { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public Voucher? Voucher { get; set; }
    }

    /// <summary>
    /// Engine tính giá khuyến mãi & kiểm tra voucher. Trong mỗi đơn chỉ chọn một nhóm
    /// ưu đãi tốt nhất: giảm sản phẩm, giảm hóa đơn hoặc voucher.
    /// </summary>
    public class PromotionPricingService
    {
        public PricingCalculationResult Calculate(
            IReadOnlyList<PricingCartLineInput> items,
            IReadOnlyList<PromotionProgram> activePromotions,
            IReadOnlyList<PromotionProduct> activePromotionProducts,
            Voucher? voucher,
            DateTime now)
        {
            var result = new PricingCalculationResult
            {
                OriginalSubTotal = items.Sum(i => i.UnitPrice * i.Quantity)
            };

            if (items.Count == 0)
            {
                return result;
            }

            // Lọc các chương trình đang active và trong thời gian hiệu lực
            var validPromos = activePromotions
                .Where(p => p.IsCurrentlyActive(now))
                .ToDictionary(p => p.MaCTKM);

            // Giảm phần trăm và giảm tiền trực tiếp là hai phương án thay thế nhau.
            var percentPlan = EvaluateProductPlan(items, validPromos, activePromotionProducts, "percent");
            var fixedPlan = EvaluateProductPlan(items, validPromos, activePromotionProducts, "fixed");

            var percentTotal = percentPlan.Sum(x => x.DiscountAmount);
            var fixedTotal = fixedPlan.Sum(x => x.DiscountAmount);
            var bestProductPlan = percentTotal >= fixedTotal ? percentPlan : fixedPlan;
            var bestProductDiscount = Math.Max(percentTotal, fixedTotal);
            var productMode = percentTotal >= fixedTotal ? "percent" : "fixed";

            // Giảm theo hóa đơn được so sánh độc lập với giảm sản phẩm và voucher.
            var eligibleOrderTier = validPromos.Values
                .SelectMany(promotion => GetOrderDiscountTiers(promotion)
                    .Where(tier => result.OriginalSubTotal >= tier.MinOrderAmount)
                    .Select(tier => new
                    {
                        Promotion = promotion,
                        tier.DiscountAmount
                    }))
                .OrderByDescending(tier => Math.Min(tier.DiscountAmount, result.OriginalSubTotal))
                .FirstOrDefault();
            var orderDiscount = eligibleOrderTier == null
                ? 0m
                : Math.Min(eligibleOrderTier.DiscountAmount, result.OriginalSubTotal);
            var voucherDiscount = voucher != null && result.OriginalSubTotal >= voucher.DonToiThieu
                ? CalculateVoucherDiscount(voucher, result.OriginalSubTotal)
                : 0m;

            // Tie-break deterministically: product promotion, invoice promotion, then voucher.
            result.Lines = CreateUndiscountedLines(items);
            if (bestProductDiscount > 0m && bestProductDiscount >= orderDiscount && bestProductDiscount >= voucherDiscount)
            {
                result.Lines = bestProductPlan;
                result.ProductDiscountAmount = bestProductDiscount;
                result.SelectedProductDiscountMode = productMode;
                result.SelectedDiscountSource = "product";
                result.SelectedDiscountLabel = productMode == "percent" ? "Giảm theo sản phẩm (%)" : "Giảm tiền trực tiếp sản phẩm";
                result.SelectedPromotionProgramId = result.Lines.FirstOrDefault(line => line.PromotionId.HasValue)?.PromotionId;
            }
            else if (orderDiscount > 0m && orderDiscount >= voucherDiscount)
            {
                result.OrderThresholdDiscountAmount = orderDiscount;
                result.OrderThresholdPromotionId = eligibleOrderTier!.Promotion.MaCTKM;
                result.OrderThresholdPromotionName = eligibleOrderTier.Promotion.TenCTKM;
                result.SelectedDiscountSource = "order";
                result.SelectedDiscountLabel = $"Giảm hóa đơn · {eligibleOrderTier.Promotion.TenCTKM}";
                result.SelectedPromotionProgramId = eligibleOrderTier.Promotion.MaCTKM;
            }
            else if (voucherDiscount > 0m && voucher != null)
            {
                result.VoucherDiscountAmount = voucherDiscount;
                result.AppliedVoucherId = voucher.MaVoucher;
                result.AppliedVoucherCode = voucher.MaCode;
                result.SelectedDiscountSource = "voucher";
                result.SelectedDiscountLabel = $"Voucher · {voucher.MaCode}";
                foreach (var line in result.Lines)
                {
                    line.VoucherId = voucher.MaVoucher;
                }
            }

            result.SubTotalAfterProductDiscount = Math.Max(0m, result.OriginalSubTotal - result.ProductDiscountAmount);

            return result;
        }

        private static List<PricingLineSnapshot> CreateUndiscountedLines(IReadOnlyList<PricingCartLineInput> items) =>
            items.Select(item => new PricingLineSnapshot
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                OriginalPrice = item.UnitPrice * item.Quantity,
                DiscountAmount = 0m,
                FinalPrice = item.UnitPrice * item.Quantity
            }).ToList();

        public static decimal CalculateVoucherDiscount(Voucher voucher, decimal orderAmount)
        {
            var boundedAmount = Math.Max(0m, orderAmount);
            var discount = voucher.EffectiveDiscountType == 1
                ? Math.Round(boundedAmount * voucher.GiaTriGiam / 100m, 0)
                : voucher.GiaTriGiam;
            if (voucher.EffectiveDiscountType == 1 && voucher.GiamToiDa.HasValue && voucher.GiamToiDa.Value > 0m)
            {
                discount = Math.Min(discount, voucher.GiamToiDa.Value);
            }
            return Math.Min(Math.Max(0m, discount), boundedAmount);
        }

        private static List<PricingLineSnapshot> EvaluateProductPlan(
            IReadOnlyList<PricingCartLineInput> items,
            IReadOnlyDictionary<int, PromotionProgram> validPromos,
            IReadOnlyList<PromotionProduct> activePromotionProducts,
            string targetDiscountType)
        {
            var snapshots = new List<PricingLineSnapshot>(items.Count);

            foreach (var item in items)
            {
                var lineOriginal = item.UnitPrice * item.Quantity;
                decimal bestDiscount = 0m;
                int? bestPromoId = null;

                // Tìm tất cả khuyến mãi sản phẩm đang gắn cho món này thuộc targetDiscountType
                var candidates = activePromotionProducts
                    .Where(pp => pp.TrangThai && pp.MaSP == item.ProductId && pp.MaCTKM.HasValue && validPromos.ContainsKey(pp.MaCTKM.Value))
                    .Select(pp => new { Link = pp, Program = validPromos[pp.MaCTKM!.Value] })
                    .Where(candidate => candidate.Link.LoaiGiamGia == (targetDiscountType == "percent" ? 1 : 2)
                        && !string.Equals(candidate.Program.DiscountType, "order_threshold", StringComparison.OrdinalIgnoreCase));

                foreach (var candidate in candidates)
                {
                    var promo = candidate.Program;
                    var link = candidate.Link;
                    var discountValue = link.GiaTriGiam > 0m ? link.GiaTriGiam : promo.DiscountValue;
                    decimal perUnitDiscount;
                    if (string.Equals(targetDiscountType, "percent", StringComparison.OrdinalIgnoreCase))
                    {
                        perUnitDiscount = Math.Round(item.UnitPrice * discountValue / 100m, 0);
                        if (promo.MaxDiscountAmount.HasValue && promo.MaxDiscountAmount.Value > 0)
                        {
                            perUnitDiscount = Math.Min(perUnitDiscount, promo.MaxDiscountAmount.Value);
                        }
                    }
                    else
                    {
                        perUnitDiscount = discountValue;
                    }

                    var candidateLineDiscount = Math.Min(lineOriginal, Math.Max(0m, perUnitDiscount * item.Quantity));
                    if (candidateLineDiscount > bestDiscount)
                    {
                        bestDiscount = candidateLineDiscount;
                        bestPromoId = promo.MaCTKM;
                    }
                }

                snapshots.Add(new PricingLineSnapshot
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    OriginalPrice = lineOriginal,
                    DiscountAmount = bestDiscount,
                    FinalPrice = Math.Max(0m, lineOriginal - bestDiscount),
                    PromotionId = bestPromoId,
                    AppliedDiscountType = bestPromoId.HasValue ? targetDiscountType : null
                });
            }

            return snapshots;
        }

        public static IReadOnlyList<(decimal MinOrderAmount, decimal DiscountAmount)> GetOrderDiscountTiers(
            PromotionProgram promotion)
        {
            if (promotion.OrderDiscountTiers.Count > 0)
            {
                return promotion.OrderDiscountTiers
                    .Select(tier => (tier.MinOrderAmount, tier.DiscountAmount))
                    .ToArray();
            }

            var legacyDiscount = promotion.OrderDiscountValue
                ?? (string.Equals(promotion.DiscountType, "order_threshold", StringComparison.OrdinalIgnoreCase)
                    ? promotion.DiscountValue
                    : (decimal?)null);
            if (!legacyDiscount.HasValue)
            {
                return Array.Empty<(decimal MinOrderAmount, decimal DiscountAmount)>();
            }

            var legacyMinimum = promotion.OrderMinOrderAmount
                ?? (string.Equals(promotion.DiscountType, "order_threshold", StringComparison.OrdinalIgnoreCase)
                    ? promotion.MinOrderAmount
                    : 0m);
            return new[] { (legacyMinimum, legacyDiscount.Value) };
        }

        /// <summary>
        /// Kiểm tra voucher theo đúng thứ tự bắt buộc:
        /// 1. Tồn tại & chương trình đang active
        /// 2. Trong thời gian hiệu lực
        /// 3. Chưa vượt max_uses (multi) hoặc chưa dùng (single)
        /// 4. Nếu là voucher đổi điểm: kiểm tra khách đủ điểm points_cost
        /// 5. Đơn hàng đáp ứng điều kiện DonToiThieu
        /// </summary>
        public VoucherValidationResult ValidateVoucher(
            Voucher? voucher,
            PromotionProgram? linkedProgram,
            Customer? currentCustomer,
            decimal orderSubTotalAfterProductDiscount,
            DateTime now)
        {
            if (voucher == null)
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.NotFound,
                    ErrorMessage = "Mã voucher không tồn tại."
                };
            }

            if (!voucher.TrangThai || (linkedProgram != null && !string.Equals(linkedProgram.Status, "active", StringComparison.OrdinalIgnoreCase)))
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.InactiveProgram,
                    ErrorMessage = "Voucher hoặc chương trình khuyến mãi hiện không hoạt động."
                };
            }

            if ((voucher.NgayBatDau.HasValue && now < voucher.NgayBatDau.Value)
                || (linkedProgram?.NgayBatDau.HasValue == true && now < linkedProgram.NgayBatDau.Value))
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.NotStarted,
                    ErrorMessage = "Mã voucher chưa đến thời gian áp dụng."
                };
            }

            if ((voucher.NgayKetThuc.HasValue && now > voucher.NgayKetThuc.Value)
                || (linkedProgram?.NgayKetThuc.HasValue == true && now > linkedProgram.NgayKetThuc.Value))
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.Expired,
                    ErrorMessage = "Mã voucher đã hết hạn sử dụng."
                };
            }

            if (voucher.IsSingleUse && voucher.SoLuongDaDung >= 1)
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.AlreadyUsedSingle,
                    ErrorMessage = "Voucher dùng 1 lần này đã được sử dụng."
                };
            }

            if (voucher.SoLuongDaDung >= voucher.SoLuongToiDa)
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.MaxUsesReached,
                    ErrorMessage = "Mã voucher đã hết lượt sử dụng."
                };
            }

            var audienceType = string.IsNullOrWhiteSpace(voucher.AudienceType) ? "all" : voucher.AudienceType;

            var customerAssignment = currentCustomer == null
                ? null
                : voucher.CustomerAssignments.FirstOrDefault(assignment => assignment.MaKH == currentCustomer.MaKH);
            var isSelectedCustomer = customerAssignment != null
                || voucher.MaKH == currentCustomer?.MaKH;
            var isEligible = audienceType switch
            {
                "selected" => currentCustomer != null && isSelectedCustomer,
                "tier" => currentCustomer != null
                    && string.Equals(voucher.AudienceTier, currentCustomer.HangTV, StringComparison.OrdinalIgnoreCase),
                _ => !voucher.MaKH.HasValue || voucher.MaKH == currentCustomer?.MaKH
            };

            if (!isEligible)
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.NotOwner,
                    ErrorMessage = audienceType switch
                    {
                        "tier" => $"Voucher này chỉ dành cho khách hàng hạng {voucher.AudienceTier}.",
                        "selected" => "Voucher cá nhân này không thuộc tài khoản của bạn.",
                        _ => "Voucher cá nhân này không thuộc tài khoản của bạn."
                    }
                };
            }

            if (customerAssignment?.IsUsed == true)
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.AlreadyUsedByCustomer,
                    ErrorMessage = "Bạn đã sử dụng voucher này."
                };
            }

            // Voucher đổi điểm cũ có thể gắn trực tiếp với một khách hàng.
            if (voucher.IsRedeemableByPoints && !voucher.MaKH.HasValue && voucher.PointsCost > 0)
            {
                if (currentCustomer == null)
                {
                    return new VoucherValidationResult
                    {
                        Status = VoucherValidationStatus.LoginRequiredForPoints,
                        ErrorMessage = $"Vui lòng đăng nhập để sử dụng voucher đổi {voucher.PointsCost} điểm."
                    };
                }

                if (currentCustomer.DiemTichLuy < voucher.PointsCost)
                {
                    return new VoucherValidationResult
                    {
                        Status = VoucherValidationStatus.InsufficientPoints,
                        ErrorMessage = $"Không đủ điểm để áp dụng mã này (cần {voucher.PointsCost} điểm, bạn đang có {currentCustomer.DiemTichLuy} điểm)."
                    };
                }
            }

            if (orderSubTotalAfterProductDiscount < voucher.DonToiThieu)
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.MinOrderNotMet,
                    ErrorMessage = $"Đơn hàng chưa đạt điều kiện tối thiểu {voucher.DonToiThieu:N0} đ (sau giảm sản phẩm)."
                };
            }

            return new VoucherValidationResult
            {
                Status = VoucherValidationStatus.Valid,
                Voucher = voucher
            };
        }
    }
}
