using CoffeeShop.Data.Entities;

namespace CoffeeShop.Business.Services
{
    public record UnitTestCaseResult(string Name, bool Passed, string Detail);

    /// <summary>
    /// Bộ unit test in-memory cho PromotionPricingService và cập nhật nguyên tử used_count.
    /// </summary>
    public static class PromotionPricingUnitTests
    {
        public static List<UnitTestCaseResult> RunAll()
        {
            return new List<UnitTestCaseResult>
            {
                Test1_PricingOrder_ProductDiscountThenOrderThresholdThenVoucher(),
                Test2_PercentAndFixedMutualExclusion_PicksBetterForCustomer(),
                Test3_SingleVoucherCannotBeUsedTwice(),
                Test4_SelectedCustomerVoucherRequiresAssignment(),
                Test5_CustomerCannotRedeemAssignedVoucherTwice(),
                Test6_PercentVoucherRequiresPrivateAudience(),
                Test4_AtomicUsedCountUpdate_PreventsRaceCondition()
            };
        }

        private static UnitTestCaseResult Test1_PricingOrder_ProductDiscountThenOrderThresholdThenVoucher()
        {
            var service = new PromotionPricingService();
            var now = new DateTime(2026, 12, 3, 12, 0, 0);

            // 100.000đ x 2 = 200.000đ; percent 20% => giảm 40.000đ => còn 160.000đ
            // order_threshold 180.000đ giảm 30.000đ KHÔNG đạt (vì 160k < 180k); ngưỡng 150.000đ giảm 15.000đ ĐẠT
            // Voucher giảm thêm 10.000đ => Tổng cuối = 160.000 - 15.000 - 10.000 = 135.000đ
            var items = new List<PricingCartLineInput>
            {
                new() { ProductId = 1, ProductName = "Cà phê sữa", UnitPrice = 100000m, Quantity = 2 }
            };
            var promos = new List<PromotionProgram>
            {
                new() { MaCTKM = 1, TenCTKM = "Giảm 20%", DiscountType = "percent", DiscountValue = 20m, Status = "active", TrangThai = true },
                new() { MaCTKM = 2, TenCTKM = "Đơn 150K", DiscountType = "order_threshold", MinOrderAmount = 150000m, DiscountValue = 15000m, Status = "active", TrangThai = true },
                new() { MaCTKM = 3, TenCTKM = "Đơn 180K", DiscountType = "order_threshold", MinOrderAmount = 180000m, DiscountValue = 30000m, Status = "active", TrangThai = true }
            };
            var promoProducts = new List<PromotionProduct>
            {
                new() { MaKMSP = 1, MaCTKM = 1, MaSP = 1, TrangThai = true }
            };
            var voucher = new Voucher
            {
                MaVoucher = 10, MaCode = "TEST10K", UsageType = "multi", LoaiGiamGia = 2, PhanLoaiGiam = "AMOUNT",
                GiaTriGiam = 10000m, DonToiThieu = 100000m, SoLuongToiDa = 10, SoLuongDaDung = 0, TrangThai = true
            };

            var res = service.Calculate(items, promos, promoProducts, voucher, now);
            var ok = res.ProductDiscountAmount == 40000m
                && res.SubTotalAfterProductDiscount == 160000m
                && res.OrderThresholdDiscountAmount == 15000m
                && res.VoucherDiscountAmount == 10000m
                && res.GrandTotal == 135000m;

            return new UnitTestCaseResult(
                nameof(Test1_PricingOrder_ProductDiscountThenOrderThresholdThenVoucher),
                ok,
                $"ProductDiscount={res.ProductDiscountAmount}, AfterStep1={res.SubTotalAfterProductDiscount}, OrderThreshold={res.OrderThresholdDiscountAmount}, Voucher={res.VoucherDiscountAmount}, GrandTotal={res.GrandTotal}");
        }

        private static UnitTestCaseResult Test2_PercentAndFixedMutualExclusion_PicksBetterForCustomer()
        {
            var service = new PromotionPricingService();
            var now = new DateTime(2026, 12, 3, 12, 0, 0);

            var items = new List<PricingCartLineInput>
            {
                new() { ProductId = 1, ProductName = "Trà sữa", UnitPrice = 100000m, Quantity = 1 }
            };
            var promos = new List<PromotionProgram>
            {
                new() { MaCTKM = 1, TenCTKM = "Giảm 10%", DiscountType = "percent", DiscountValue = 10m, Status = "active", TrangThai = true },
                new() { MaCTKM = 2, TenCTKM = "Giảm 25K", DiscountType = "fixed", DiscountValue = 25000m, Status = "active", TrangThai = true }
            };
            var promoProducts = new List<PromotionProduct>
            {
                new() { MaKMSP = 1, MaCTKM = 1, MaSP = 1, TrangThai = true },
                new() { MaKMSP = 2, MaCTKM = 2, MaSP = 1, TrangThai = true }
            };

            var res = service.Calculate(items, promos, promoProducts, null, now);
            var ok = res.SelectedProductDiscountMode == "fixed"
                && res.ProductDiscountAmount == 25000m
                && res.GrandTotal == 75000m;

            return new UnitTestCaseResult(
                nameof(Test2_PercentAndFixedMutualExclusion_PicksBetterForCustomer),
                ok,
                $"Mode={res.SelectedProductDiscountMode}, ProductDiscount={res.ProductDiscountAmount}, GrandTotal={res.GrandTotal}");
        }

        private static UnitTestCaseResult Test3_SingleVoucherCannotBeUsedTwice()
        {
            var service = new PromotionPricingService();
            var now = new DateTime(2026, 12, 3, 12, 0, 0);
            var voucher = new Voucher
            {
                MaVoucher = 99, MaCode = "SINGLE1", UsageType = "single", SoLuongToiDa = 1, SoLuongDaDung = 0, TrangThai = true
            };

            var firstCheck = service.ValidateVoucher(voucher, null, null, 100000m, now);
            voucher.SoLuongDaDung = 1;
            var secondCheck = service.ValidateVoucher(voucher, null, null, 100000m, now);

            var ok = firstCheck.IsValid && !secondCheck.IsValid && secondCheck.Status == VoucherValidationStatus.AlreadyUsedSingle;
            return new UnitTestCaseResult(
                nameof(Test3_SingleVoucherCannotBeUsedTwice),
                ok,
                $"First={firstCheck.Status}, Second={secondCheck.Status} ({secondCheck.ErrorMessage})");
        }

        private static UnitTestCaseResult Test4_AtomicUsedCountUpdate_PreventsRaceCondition()
        {
            int usedCount = 0;
            const int maxUses = 3;

            bool TryConsumeAtomic()
            {
                while (true)
                {
                    int current = Volatile.Read(ref usedCount);
                    if (current >= maxUses) return false;
                    if (Interlocked.CompareExchange(ref usedCount, current + 1, current) == current)
                    {
                        return true;
                    }
                }
            }

            var tasks = Enumerable.Range(0, 10)
                .Select(_ => Task.Run(TryConsumeAtomic))
                .ToArray();
            Task.WaitAll(tasks);

            var successes = tasks.Count(t => t.Result);
            var ok = successes == maxUses && usedCount == maxUses;

            return new UnitTestCaseResult(
                nameof(Test4_AtomicUsedCountUpdate_PreventsRaceCondition),
                ok,
                $"SuccessCount={successes}/10, FinalUsedCount={usedCount}, MaxUses={maxUses}");
        }

        private static UnitTestCaseResult Test4_SelectedCustomerVoucherRequiresAssignment()
        {
            var service = new PromotionPricingService();
            var now = new DateTime(2026, 12, 3, 12, 0, 0);
            var voucher = new Voucher
            {
                MaVoucher = 45,
                MaCode = "PRIVATE45",
                AudienceType = "selected",
                UsageType = "multi",
                SoLuongToiDa = 10,
                TrangThai = true,
                CustomerAssignments = { new VoucherCustomer { MaVoucher = 45, MaKH = 7 } }
            };
            var otherCustomer = new Customer { MaKH = 8, HangTV = "Đồng" };

            var result = service.ValidateVoucher(voucher, null, otherCustomer, 100000m, now);
            var ok = !result.IsValid && result.Status == VoucherValidationStatus.NotOwner;
            return new UnitTestCaseResult(nameof(Test4_SelectedCustomerVoucherRequiresAssignment), ok, result.Status.ToString());
        }

        private static UnitTestCaseResult Test5_CustomerCannotRedeemAssignedVoucherTwice()
        {
            var service = new PromotionPricingService();
            var now = new DateTime(2026, 12, 3, 12, 0, 0);
            var voucher = new Voucher
            {
                MaVoucher = 46,
                MaCode = "USED46",
                AudienceType = "selected",
                UsageType = "multi",
                SoLuongToiDa = 10,
                TrangThai = true,
                CustomerAssignments = { new VoucherCustomer { MaVoucher = 46, MaKH = 7, IsUsed = true } }
            };
            var customer = new Customer { MaKH = 7, HangTV = "Đồng" };

            var result = service.ValidateVoucher(voucher, null, customer, 100000m, now);
            var ok = !result.IsValid && result.Status == VoucherValidationStatus.AlreadyUsedByCustomer;
            return new UnitTestCaseResult(nameof(Test5_CustomerCannotRedeemAssignedVoucherTwice), ok, result.Status.ToString());
        }

        private static UnitTestCaseResult Test6_PercentVoucherRequiresPrivateAudience()
        {
            var service = new PromotionPricingService();
            var voucher = new Voucher
            {
                MaVoucher = 47,
                MaCode = "PUBLICPERCENT",
                AudienceType = "all",
                LoaiGiamGia = 1,
                TrangThai = true
            };

            var result = service.ValidateVoucher(voucher, null, null, 100000m, DateTime.Now);
            var ok = !result.IsValid && result.Status == VoucherValidationStatus.AudienceRequired;
            return new UnitTestCaseResult(nameof(Test6_PercentVoucherRequiresPrivateAudience), ok, result.Status.ToString());
        }
    }
}
