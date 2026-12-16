namespace CoffeeShop.Business.ViewModels;

public sealed class CrmStatisticsViewModel
{
    public string Tab { get; set; } = "customers";
    public string ReportCode { get; set; } = string.Empty;
    public string ReportGeneratedBy { get; set; } = string.Empty;
    public DateTime ReportGeneratedAt { get; set; }
    public string Period { get; set; } = "30days";
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public bool RangeIsValid { get; set; }
    public int FinanceYear { get; set; }
    public string FinancePeriod { get; set; } = "quarter";
    public string FinanceSection { get; set; } = "periods";
    public string FinanceTotalLabel => Period == "custom" || FinancePeriod == "year" ? "Tổng kỳ" : "Tổng năm";
    public int TotalCustomers { get; set; }
    public int NewCustomers { get; set; }
    public int RatedFeedbackCount { get; set; }
    public int RespondedCustomerCount { get; set; }
    public int TotalFeedbackCount { get; set; }
    public double? AverageSatisfaction { get; set; }
    public List<CrmSegmentViewModel> AgeGroups { get; set; } = new();
    public List<CrmSegmentViewModel> Interests { get; set; } = new();
    public List<CrmSegmentViewModel> LoyaltyTiers { get; set; } = new();
    public List<CrmRatingViewModel> Ratings { get; set; } = new();
    public List<CrmProductRatingViewModel> TopProducts { get; set; } = new();
    public List<CrmProductRatingViewModel> LowestProducts { get; set; } = new();
    public List<CrmMonthlyRatingViewModel> MonthlyRatings { get; set; } = new();
    public List<CrmSurveyParticipationViewModel> Surveys { get; set; } = new();
    public decimal TotalCompletedRevenue { get; set; }
    public int CompletedInvoiceCount { get; set; }
    public decimal TotalApprovedPurchases { get; set; }
    public decimal RevenueMinusPurchases { get; set; }
    public decimal PreviousRevenue { get; set; }
    public decimal PreviousPurchases { get; set; }
    public decimal PreviousDifference => PreviousRevenue - PreviousPurchases;
    public bool HasPreviousPeriodData { get; set; }
    public bool HasPreviousRevenueData { get; set; }
    public bool HasPreviousPurchaseData { get; set; }
    public List<FinancePeriodViewModel> ProfitStatistics { get; set; } = new();
    public List<ProductStatisticsRowViewModel> ProductStatistics { get; set; } = new();
    public List<StaffStatisticsRowViewModel> StaffStatistics { get; set; } = new();
    public List<InvoiceStatisticsItemViewModel> InvoiceStatistics { get; set; } = new();
    public List<FinancePeriodViewModel> FinancialPeriods { get; set; } = new();
    public List<int> StaffReportYears { get; set; } = new();
    public List<StaffRevenueViewModel> StaffRevenue { get; set; } = new();
    public decimal UnassignedStaffRevenue { get; set; }
    public double UnassignedStaffRevenuePercentage { get; set; }
    public string TopStaffName { get; set; } = "—";
    public decimal TopStaffRevenue { get; set; }
    public List<ProductQuarterRevenueViewModel> ProductQuarterRevenue { get; set; } = new();
    public List<ProductPeriodRankingViewModel> ProductPeriodRankings { get; set; } = new();
    public string ProductValueMode { get; set; } = "revenue";
    public string? ProductCategory { get; set; }
    public List<string> ProductCategories { get; set; } = new();
    public List<StatisticsTripleViewModel> StatisticsRows { get; set; } = new();
    public List<InvoicePeriodBucketViewModel> InvoicePeriodBuckets { get; set; } = new();
    public List<InvoiceStatusSummaryViewModel> InvoiceStatusBreakdown { get; set; } = new();

    // Thống kê hóa đơn theo khoảng ngày A -> B
    public DateTime InvoiceFromDate { get; set; }
    public DateTime InvoiceToDate { get; set; }
    public string InvoiceSortOrder { get; set; } = "desc"; // "desc" (mới nhất) hoặc "asc" (cũ nhất)
    public string InvoicePeriodType { get; set; } = "quarter";
    public int InvoiceMonth { get; set; }
    public int InvoiceQuarter { get; set; }
    public string InvoiceSortBy { get; set; } = "date-desc";
    public string InvoiceStatus { get; set; } = "all";
    public List<string> SelectedReportSections { get; set; } = new();
    public decimal RangeTotalRevenue { get; set; }
    public int RangeInvoiceCount { get; set; }
    public List<InvoiceStatisticsItemViewModel> InvoicesInRange { get; set; } = new();

    public List<int> AvailableFinanceYears { get; set; } = new();
    public int MonthlyPanelYear { get; set; }
    public string MonthlyPanelPeriod { get; set; } = "month";
    public List<RedesignFinanceRowViewModel> MonthlyPanelRows { get; set; } = new();
    public RedesignBreakdownResultViewModel QuarterlyBreakdown { get; set; } = new();
}

public sealed class RedesignFinanceRowViewModel
{
    public string Label { get; set; } = string.Empty;
    public string ShortLabel { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public decimal Expenses { get; set; }
    public decimal Difference => Revenue - Expenses;
}

public sealed class ProductStatisticsRowViewModel
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal TotalRevenue { get; set; }
}

public sealed class StaffStatisticsRowViewModel
{
    public int StaffId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public int TotalQuantity { get; set; }
    public decimal TotalRevenue { get; set; }
}

public sealed class RedesignBreakdownCellViewModel
{
    public decimal Revenue { get; set; }
    public int Quantity { get; set; }
}

public sealed class RedesignBreakdownItemViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Dictionary<int, RedesignBreakdownCellViewModel> Cells { get; set; } = new();
    public decimal TotalRevenue { get; set; }
    public int TotalQuantity { get; set; }
}

public sealed class RedesignBreakdownResultViewModel
{
    public int Year { get; set; }
    public string Target { get; set; } = "product";
    public string Period { get; set; } = "quarter";
    public List<int> PeriodKeys { get; set; } = new();
    public List<string> PeriodLabels { get; set; } = new();
    public List<RedesignBreakdownItemViewModel> Items { get; set; } = new();
    public Dictionary<int, decimal> PeriodRevenueTotals { get; set; } = new();
    public Dictionary<int, int> PeriodQuantityTotals { get; set; } = new();
    public decimal GrandTotalRevenue { get; set; }
    public int GrandTotalQuantity { get; set; }
}

public sealed class DailyFinanceBreakdownRowViewModel
{
    public string DateLabel { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public decimal Revenue { get; set; }
    public decimal Expenses { get; set; }
    public decimal Difference => Revenue - Expenses;
}

public sealed class DailyFinanceBreakdownResultViewModel
{
    public string FromDate { get; set; } = string.Empty;
    public string ToDate { get; set; } = string.Empty;
    public int TotalInvoices { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal TotalDifference => TotalRevenue - TotalExpenses;
    public List<DailyFinanceBreakdownRowViewModel> Days { get; set; } = new();
}

public sealed class InvoiceStatisticsItemViewModel
{
    public int MaHD { get; set; }
    public string HoTenNguoiNhan { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string SdtNguoiNhan { get; set; } = string.Empty;
    public string StaffName { get; set; } = "—";
    public DateTime NgayTao { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string PhuongThucThanhToan { get; set; } = string.Empty;
}

public sealed class FinancePeriodViewModel
{
    public string Label { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public decimal Purchases { get; set; }
    public decimal Difference => Revenue - Purchases;
}

public sealed class InvoicePeriodBucketViewModel
{
    public string Label { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class InvoiceStatusSummaryViewModel
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public decimal Revenue { get; set; }
    public decimal PercentageOfValue { get; set; }
}

public sealed class StaffRevenueViewModel
{
    public string Name { get; set; } = string.Empty;
    public Dictionary<int, decimal> RevenueByYear { get; set; } = new();
    public Dictionary<int, int> OrderCountByYear { get; set; } = new();
    public decimal Total => RevenueByYear.Values.Sum();
    public int TotalOrders => OrderCountByYear.Values.Sum();
}

public sealed class ProductQuarterRevenueViewModel
{
    public string Name { get; set; } = string.Empty;
    public Dictionary<int, decimal> RevenueByQuarter { get; set; } = new();
    public Dictionary<int, decimal> QuantityByQuarter { get; set; } = new();
    public decimal Total => RevenueByQuarter.Values.Sum();
}

public sealed class ProductPeriodRankingViewModel
{
    public int Period { get; set; }
    public string Label { get; set; } = string.Empty;
    public List<ProductPeriodRankItemViewModel> Products { get; set; } = new();
}

public sealed class ProductPeriodRankItemViewModel
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class StatisticsTripleViewModel
{
    public string Row { get; set; } = string.Empty;
    public string Column { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public sealed class CrmRatingViewModel
{
    public int Rating { get; set; }
    public int Count { get; set; }
    public double Percentage { get; set; }
}

public sealed class CrmProductRatingViewModel
{
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Average { get; set; }
}

public sealed class CrmMonthlyRatingViewModel
{
    public string Month { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Average { get; set; }
}

public sealed class CrmSurveyParticipationViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int TargetCount { get; set; }
    public int ResponseCount { get; set; }
    public double Percentage { get; set; }
}
