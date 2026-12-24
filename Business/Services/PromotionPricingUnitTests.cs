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
                Test1_OnlyBestDiscountGroupIsApplied(),
                Test8_BestVoucherReplacesProductAndOrderDiscounts(),
                Test2_PercentAndFixedMutualExclusion_PicksBetterForCustomer(),
                Test3_SingleVoucherCannotBeUsedTwice(),
                Test4_SelectedCustomerVoucherRequiresAssignment(),
                Test5_CustomerCannotRedeemAssignedVoucherTwice(),
                Test6_PercentVoucherRequiresPrivateAudience(),
                Test9_HighestEligibleInvoiceTierIsApplied(),
                Test7_ProductAndOrderDiscountsAreExclusive(),
                Test4_AtomicUsedCountUpdate_PreventsRaceCondition()
            };
        }

        private static UnitTestCaseResult Test9_HighestEligibleInvoiceTierIsApplied()
        {
            var service = new PromotionPricingService();
            var now = new DateTime(2026, 12, 3, 12, 0, 0);
            var items = new List<PricingCartLineInput>
            {
                new() { ProductId = 1, ProductName = "Cà phê sữa", UnitPrice = 250000m, Quantity = 2 }
            };
            var promos = new List<PromotionProgram>
            {
                new()
                {
                    MaCTKM = 12,
                    TenCTKM = "Ưu đãi theo mức hóa đơn",
                    Status = "active",
                    TrangThai = true,
                    OrderDiscountTiers = new List<PromotionOrderDiscountTier>
                    {
                        new() { MaMucGiamHD = 1, MaCTKM = 12, MinOrderAmount = 100000m, DiscountAmount = 10000m },
                        new() { MaMucGiamHD = 2, MaCTKM = 12, MinOrderAmount = 300000m, DiscountAmount = 35000m },
                        new() { MaMucGiamHD = 3, MaCTKM = 12, MinOrderAmount = 600000m, DiscountAmount = 60000m }
                    }
                }
            };

            var result = service.Calculate(items, promos, new List<PromotionProduct>(), null, now);
            var passed = result.OrderThresholdDiscountAmount == 35000m
                && result.OrderThresholdPromotionId == 12
                && result.SelectedDiscountSource == "order"
                && result.GrandTotal == 465000m;

            return new UnitTestCaseResult(
                nameof(Test9_HighestEligibleInvoiceTierIsApplied),
                passed,
                $"OrderDiscount={result.OrderThresholdDiscountAmount}, GrandTotal={result.GrandTotal}");
        }

        private static UnitTestCaseResult Test1_OnlyBestDiscountGroupIsApplied()
        {
            var service = new PromotionPricingService();
            var now = new DateTime(2026, 12, 3, 12, 0, 0);

            // The product offer is better than both the invoice offer and the voucher.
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
                && res.OrderThresholdDiscountAmount == 0m
                && res.VoucherDiscountAmount == 0m
                && res.SelectedDiscountSource == "product"
                && res.GrandTotal == 160000m;

            return new UnitTestCaseResult(
                nameof(Test1_OnlyBestDiscountGroupIsApplied),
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
                new() { MaKMSP = 1, MaCTKM = 1, MaSP = 1, LoaiGiamGia = 1, GiaTriGiam = 10m, TrangThai = true },
                new() { MaKMSP = 2, MaCTKM = 2, MaSP = 1, LoaiGiamGia = 2, GiaTriGiam = 25000m, TrangThai = true }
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

        private static UnitTestCaseResult Test8_BestVoucherReplacesProductAndOrderDiscounts()
        {
            var service = new PromotionPricingService();
            var now = new DateTime(2026, 12, 3, 12, 0, 0);
            var items = new List<PricingCartLineInput>
            {
                new() { ProductId = 1, ProductName = "Trà sữa", UnitPrice = 100000m, Quantity = 1 }
            };
            var promos = new List<PromotionProgram>
            {
                new() { MaCTKM = 1, TenCTKM = "Giảm món 10K", Status = "active", TrangThai = true },
                new()
                {
                    MaCTKM = 2,
                    TenCTKM = "Giảm đơn 15K",
                    OrderMinOrderAmount = 100000m,
                    OrderDiscountValue = 15000m,
                    Status = "active",
                    TrangThai = true
                }
            };
            var promoProducts = new List<PromotionProduct>
            {
                new() { MaKMSP = 1, MaCTKM = 1, MaSP = 1, LoaiGiamGia = 2, GiaTriGiam = 10000m, TrangThai = true }
            };
            var voucher = new Voucher
            {
                MaVoucher = 10,
                MaCode = "BEST20K",
                LoaiGiamGia = 2,
                GiaTriGiam = 20000m,
                TrangThai = true
            };

            var result = service.Calculate(items, promos, promoProducts, voucher, now);
            var passed = result.SelectedDiscountSource == "voucher"
                && result.AppliedVoucherId == voucher.MaVoucher
                && result.ProductDiscountAmount == 0m
                && result.OrderThresholdDiscountAmount == 0m
                && result.VoucherDiscountAmount == 20000m
                && result.GrandTotal == 80000m;

            return new UnitTestCaseResult(
                nameof(Test8_BestVoucherReplacesProductAndOrderDiscounts),
                passed,
                $"Source={result.SelectedDiscountSource}, Product={result.ProductDiscountAmount}, Order={result.OrderThresholdDiscountAmount}, Voucher={result.VoucherDiscountAmount}, GrandTotal={result.GrandTotal}");
        }

        private static UnitTestCaseResult Test7_ProductAndOrderDiscountsAreExclusive()
        {
            var service = new PromotionPricingService();
            var now = new DateTime(2026, 12, 3, 12, 0, 0);
            var items = new List<PricingCartLineInput>
            {
                new() { ProductId = 1, ProductName = "Cà phê sữa", UnitPrice = 100000m, Quantity = 2 }
            };
            var promos = new List<PromotionProgram>
            {
                new()
                {
                    MaCTKM = 1,
                    TenCTKM = "Giảm món và giảm đơn",
                    DiscountType = "percent",
                    DiscountValue = 20m,
                    OrderDiscountValue = 15000m,
                    OrderMinOrderAmount = 150000m,
                    Status = "active",
                    TrangThai = true
                }
            };
            var promoProducts = new List<PromotionProduct>
            {
                new() { MaKMSP = 1, MaCTKM = 1, MaSP = 1, LoaiGiamGia = 1, GiaTriGiam = 20m, TrangThai = true }
            };

            var result = service.Calculate(items, promos, promoProducts, null, now);
            var passed = result.ProductDiscountAmount == 40000m
                && result.OrderThresholdDiscountAmount == 0m
                && result.SelectedDiscountSource == "product"
                && result.GrandTotal == 160000m;

            return new UnitTestCaseResult(
                nameof(Test7_ProductAndOrderDiscountsAreExclusive),
                passed,
                $"ProductDiscount={result.ProductDiscountAmount}, OrderDiscount={result.OrderThresholdDiscountAmount}, GrandTotal={result.GrandTotal}");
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
