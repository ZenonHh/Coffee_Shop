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
    /// Engine tính giá khuyến mãi & kiểm tra voucher theo đúng thứ tự:
    /// 1) Giảm giá sản phẩm (percent hoặc fixed, KHÔNG đi chung trong 1 hóa đơn -> chọn phương án có lợi nhất)
    /// 2) Tổng tiền sau bước 1
    /// 3) Giảm theo ngưỡng hóa đơn (order_threshold) trên tổng sau bước 1
    /// 4) Áp dụng voucher (nếu có)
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

            // Bước 1: Tính thử 2 phương án độc lập (chỉ percent vs chỉ fixed) để đảm bảo ràng buộc
            // không áp dụng percent và fixed cùng lúc trên cùng 1 hóa đơn.
            var percentPlan = EvaluateProductPlan(items, validPromos, activePromotionProducts, "percent");
            var fixedPlan = EvaluateProductPlan(items, validPromos, activePromotionProducts, "fixed");

            var percentTotal = percentPlan.Sum(x => x.DiscountAmount);
            var fixedTotal = fixedPlan.Sum(x => x.DiscountAmount);

            List<PricingLineSnapshot> chosenLines;
            if (percentTotal == 0m && fixedTotal == 0m)
            {
                chosenLines = items.Select(i => new PricingLineSnapshot
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    OriginalPrice = i.UnitPrice * i.Quantity,
                    DiscountAmount = 0m,
                    FinalPrice = i.UnitPrice * i.Quantity
                }).ToList();
                result.SelectedProductDiscountMode = null;
            }
            else if (percentTotal >= fixedTotal)
            {
                chosenLines = percentPlan;
                result.SelectedProductDiscountMode = "percent";
            }
            else
            {
                chosenLines = fixedPlan;
                result.SelectedProductDiscountMode = "fixed";
            }

            result.Lines = chosenLines;
            result.ProductDiscountAmount = chosenLines.Sum(l => l.DiscountAmount);

            // Bước 2: Tính tổng tiền sau khi đã trừ giảm giá sản phẩm
            result.SubTotalAfterProductDiscount = Math.Max(0m, result.OriginalSubTotal - result.ProductDiscountAmount);

            // Bước 3: Áp dụng order_threshold trên tổng tiền sau bước 2 (chọn mức có lợi nhất cho khách)
            var eligibleOrderPromo = validPromos.Values
                .Where(p => string.Equals(p.DiscountType, "order_threshold", StringComparison.OrdinalIgnoreCase)
                    && result.SubTotalAfterProductDiscount >= p.MinOrderAmount)
                .OrderByDescending(p => p.DiscountValue)
                .FirstOrDefault();

            if (eligibleOrderPromo != null && result.SubTotalAfterProductDiscount > 0m)
            {
                result.OrderThresholdDiscountAmount = Math.Min(eligibleOrderPromo.DiscountValue, result.SubTotalAfterProductDiscount);
                result.OrderThresholdPromotionId = eligibleOrderPromo.MaCTKM;
                result.OrderThresholdPromotionName = eligibleOrderPromo.TenCTKM;
            }

            // Bước 4: Áp dụng voucher (nếu có và hợp lệ với tổng sau bước 2)
            var remainingAfterOrderThreshold = Math.Max(0m, result.SubTotalAfterProductDiscount - result.OrderThresholdDiscountAmount);
            if (voucher != null && remainingAfterOrderThreshold > 0m && result.SubTotalAfterProductDiscount >= voucher.DonToiThieu)
            {
                decimal voucherDiscount = 0m;
                var isPercentVoucher = voucher.EffectiveDiscountType == 1
                    || string.Equals(voucher.PhanLoaiGiam, "PERCENT", StringComparison.OrdinalIgnoreCase);

                if (isPercentVoucher)
                {
                    voucherDiscount = Math.Round(remainingAfterOrderThreshold * voucher.GiaTriGiam / 100m, 0);
                    if (voucher.GiamToiDa.HasValue && voucher.GiamToiDa.Value > 0)
                    {
                        voucherDiscount = Math.Min(voucherDiscount, voucher.GiamToiDa.Value);
                    }
                }
                else
                {
                    voucherDiscount = voucher.GiaTriGiam;
                }

                result.VoucherDiscountAmount = Math.Min(Math.Max(0m, voucherDiscount), remainingAfterOrderThreshold);
                result.AppliedVoucherId = voucher.MaVoucher;
                result.AppliedVoucherCode = voucher.MaCode;

                // Gắn voucher_id vào snapshot các dòng (nếu có dòng nào nhận voucher)
                foreach (var line in result.Lines)
                {
                    line.VoucherId = voucher.MaVoucher;
                }
            }

            return result;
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
                    .Select(pp => validPromos[pp.MaCTKM!.Value])
                    .Where(promo => string.Equals(promo.DiscountType, targetDiscountType, StringComparison.OrdinalIgnoreCase));

                foreach (var promo in candidates)
                {
                    decimal perUnitDiscount;
                    if (string.Equals(targetDiscountType, "percent", StringComparison.OrdinalIgnoreCase))
                    {
                        perUnitDiscount = Math.Round(item.UnitPrice * promo.DiscountValue / 100m, 0);
                        if (promo.MaxDiscountAmount.HasValue && promo.MaxDiscountAmount.Value > 0)
                        {
                            perUnitDiscount = Math.Min(perUnitDiscount, promo.MaxDiscountAmount.Value);
                        }
                    }
                    else
                    {
                        perUnitDiscount = promo.DiscountValue;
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
            if (voucher.EffectiveDiscountType == 1 && audienceType == "all")
            {
                return new VoucherValidationResult
                {
                    Status = VoucherValidationStatus.AudienceRequired,
                    ErrorMessage = "Voucher giảm phần trăm chỉ dành cho khách hàng theo hạng thẻ hoặc được chỉ định."
                };
            }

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
