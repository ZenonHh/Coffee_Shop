using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoffeeShop.Data;
using CoffeeShop.Data.Entities;
using CoffeeShop.Business.ViewModels;
using CoffeeShop.Business.Services;

namespace CoffeeShop.Areas.Admin.Controllers;

[Area("Admin")]
[Route("Admin/[controller]")]
[Authorize(Roles = "Admin,Staff,NhanVien,CRM")]
public class StatisticsController : Controller
{
    private readonly CoffeeShopDbContext _context;

    public StatisticsController(CoffeeShopDbContext context) => _context = context;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(
        string? tab = null,
        string period = "30days",
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? year = null,
        string financePeriod = "quarter",
        DateTime? invoiceFromDate = null,
        DateTime? invoiceToDate = null,
        string invoiceSortOrder = "desc",
        string productMetric = "revenue",
        string? productCategory = null,
        string financeSection = "periods",
        string? periodType = null,
        int? month = null,
        int? quarter = null,
        string? invoiceStatus = null,
        string? invoiceSortBy = null)
    {
        tab ??= User.IsInRole("CRM") ? "customers" : "finance";
        tab = tab is "customers" or "satisfaction" or "surveys" or "finance" ? tab : "customers";
        if (User.IsInRole("CRM") && string.Equals(tab, "finance", StringComparison.OrdinalIgnoreCase))
            return Forbid();
        period = period is "quarter" or "year" or "custom" ? period : "30days";
        financePeriod = financePeriod is "month" or "quarter" or "year" ? financePeriod : "quarter";
        financeSection = financeSection is "staff" or "products" or "invoices" ? financeSection : "periods";
        var today = DateTime.Today;
        var selectedInvoicePeriodType = (periodType ?? (period == "custom" ? "custom" : financePeriod)).ToLowerInvariant();
        selectedInvoicePeriodType = selectedInvoicePeriodType is "month" or "quarter" or "year" or "custom"
            ? selectedInvoicePeriodType
            : financePeriod;
        if (tab == "finance" && financeSection == "invoices")
        {
            if (selectedInvoicePeriodType == "custom")
                period = "custom";
            else
            {
                financePeriod = selectedInvoicePeriodType;
                period = "quarter";
            }
        }
        var selectedInvoiceMonth = month is >= 1 and <= 12 ? month.Value : today.Month;
        var selectedInvoiceQuarter = quarter is >= 0 and <= 4 ? quarter.Value : ((today.Month - 1) / 3) + 1;
        var selectedInvoiceStatus = (invoiceStatus ?? "all").ToLowerInvariant();
        selectedInvoiceStatus = selectedInvoiceStatus is "all" or "completed" or "cancelled"
            ? selectedInvoiceStatus
            : "all";
        var selectedInvoiceSortBy = (invoiceSortBy ?? string.Empty).ToLowerInvariant();
        selectedInvoiceSortBy = selectedInvoiceSortBy is "date-desc" or "date-asc" or "month-asc" or "quarter-asc" or "total-desc" or "total-asc"
            ? selectedInvoiceSortBy
            : invoiceSortOrder == "asc" ? "date-asc" : "date-desc";
        var financeYear = year ?? today.Year;
        var dateCalculationYear = financeYear is >= 2000 && financeYear <= today.Year
            ? financeYear
            : today.Year;
        if (tab == "finance" && selectedInvoicePeriodType != "custom")
            financePeriod = selectedInvoicePeriodType;
        var start = tab == "finance"
            ? selectedInvoicePeriodType switch
            {
                "month" => new DateTime(dateCalculationYear, selectedInvoiceMonth, 1),
                "quarter" when selectedInvoiceQuarter == 0 => new DateTime(dateCalculationYear, 1, 1),
                "quarter" => new DateTime(dateCalculationYear, ((selectedInvoiceQuarter - 1) * 3) + 1, 1),
                "year" => new DateTime(dateCalculationYear, 1, 1),
                "custom" => fromDate?.Date ?? today.AddDays(-29),
                _ => new DateTime(dateCalculationYear, 1, 1)
            }
            : period switch
        {
            "quarter" => new DateTime(today.Year, ((today.Month - 1) / 3 * 3) + 1, 1),
            "year" => new DateTime(today.Year, 1, 1),
            "custom" => fromDate?.Date ?? today.AddDays(-29),
            _ => today.AddDays(-29)
        };
        var end = tab == "finance"
            ? selectedInvoicePeriodType switch
            {
                "month" => start.AddMonths(1).AddDays(-1),
                "quarter" when selectedInvoiceQuarter == 0 => start.AddYears(1).AddDays(-1),
                "quarter" => start.AddMonths(3).AddDays(-1),
                "year" => start.AddYears(1).AddDays(-1),
                "custom" => toDate?.Date ?? today,
                _ => start.AddYears(1).AddDays(-1)
            }
            : period == "custom" ? toDate?.Date ?? today : today;
        var model = new CrmStatisticsViewModel
        {
            Tab = tab,
            Period = period,
            FromDate = start,
            ToDate = end,
            FinanceYear = financeYear,
            FinancePeriod = financePeriod,
            FinanceSection = financeSection,
            ProductValueMode = "revenue",
            ProductCategory = string.IsNullOrWhiteSpace(productCategory) ? null : productCategory,
            InvoiceFromDate = start,
            InvoiceToDate = end,
            InvoiceSortOrder = selectedInvoiceSortBy == "date-asc" ? "asc" : "desc",
            InvoicePeriodType = selectedInvoicePeriodType,
            InvoiceMonth = selectedInvoiceMonth,
            InvoiceQuarter = selectedInvoiceQuarter,
            InvoiceSortBy = selectedInvoiceSortBy,
            InvoiceStatus = selectedInvoiceStatus
        };

        if (tab == "finance" && (financeYear < 2000 || financeYear > today.Year))
            ModelState.AddModelError(nameof(year), $"Năm phải nằm trong khoảng 2000–{today.Year}.");
        if (period == "custom" && (!fromDate.HasValue || !toDate.HasValue))
            ModelState.AddModelError(nameof(fromDate), "Vui lòng chọn cả ngày bắt đầu và ngày kết thúc.");
        if (start > end)
            ModelState.AddModelError(nameof(fromDate), "Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.");

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Thống kê";
            return View(model);
        }
        model.RangeIsValid = true;

        if (tab == "finance")
        {
            await PopulateFinancialStatisticsAsync(model, financeYear, year.HasValue);
            ViewData["Title"] = "Thống kê";
            return View(model);
        }

        var endExclusive = end.AddDays(1);
        model.TotalCustomers = await _context.Customers.CountAsync();
        model.NewCustomers = await _context.Customers.CountAsync(customer =>
            customer.NgayTao >= start && customer.NgayTao < endExclusive);

        var todayForAge = DateTime.Today;
        var birthDates = await _context.Customers.AsNoTracking()
            .Select(customer => customer.NgaySinh)
            .ToListAsync();
        var knownAgeGroups = birthDates
            .Select(birthDate => CustomerCrmOptions.GetAgeGroup(birthDate, todayForAge))
            .Where(group => group != null)
            .ToList();
        model.AgeGroups = CustomerCrmOptions.AgeGroups
            .Select(group => new CrmSegmentViewModel
            {
                Label = group,
                Count = knownAgeGroups.Count(value => value == group),
                Percentage = model.TotalCustomers == 0 ? 0
                    : Math.Round(knownAgeGroups.Count(value => value == group) * 100d / model.TotalCustomers, 1)
            })
            .ToList();
        var missingBirthDates = birthDates.Count - knownAgeGroups.Count;
        model.AgeGroups.Add(new CrmSegmentViewModel
        {
            Label = "Chưa khai báo",
            Count = missingBirthDates,
            Percentage = model.TotalCustomers == 0 ? 0
                : Math.Round(missingBirthDates * 100d / model.TotalCustomers, 1)
        });

        model.LoyaltyTiers = await _context.Customers.AsNoTracking()
            .GroupBy(customer => customer.HangTV)
            .Select(group => new CrmSegmentViewModel { Label = group.Key, Count = group.Count() })
            .OrderByDescending(item => item.Count)
            .ToListAsync();
        foreach (var tier in model.LoyaltyTiers)
            tier.Percentage = model.TotalCustomers == 0 ? 0 : Math.Round(tier.Count * 100d / model.TotalCustomers, 1);

        var purchasedInterests = await _context.OrderDetails.AsNoTracking()
            .Where(detail => detail.Order != null
                && detail.Order.MaKH.HasValue
                && (detail.Order.TrangThai == OrderStatuses.Completed
                    || detail.Order.TrangThai == OrderStatuses.LegacyCompleted)
                && detail.Product != null
                && detail.Product.Category != null)
            .Select(detail => new
            {
                CustomerId = detail.Order!.MaKH!.Value,
                Interest = detail.Product!.Category!.TenLoaiSP
            })
            .ToListAsync();
        model.Interests = purchasedInterests
            .GroupBy(item => item.Interest)
            .Select(group => new CrmSegmentViewModel
            {
                Label = group.Key,
                Count = group.Select(item => item.CustomerId).Distinct().Count(),
                Percentage = model.TotalCustomers == 0 ? 0
                    : Math.Round(group.Select(item => item.CustomerId).Distinct().Count() * 100d / model.TotalCustomers, 1)
            })
            .OrderByDescending(item => item.Count)
            .ToList();

        var feedbackQuery = _context.Feedbacks.AsNoTracking()
            .Where(feedback => feedback.NgayGui >= start && feedback.NgayGui < endExclusive);
        model.TotalFeedbackCount = await feedbackQuery.CountAsync();
        model.RespondedCustomerCount = await feedbackQuery.Select(feedback => feedback.MaKH).Distinct().CountAsync();
        var ratedFeedback = await feedbackQuery
            .Where(feedback => feedback.DanhGia.HasValue)
            .Select(feedback => new { feedback.DanhGia, feedback.NgayGui })
            .ToListAsync();
        model.RatedFeedbackCount = ratedFeedback.Count;
        model.AverageSatisfaction = ratedFeedback.Count == 0 ? null : ratedFeedback.Average(item => item.DanhGia!.Value);
        model.Ratings = Enumerable.Range(1, 5)
            .Select(rating =>
            {
                var count = ratedFeedback.Count(item => item.DanhGia == rating);
                return new CrmRatingViewModel
                {
                    Rating = rating,
                    Count = count,
                    Percentage = ratedFeedback.Count == 0 ? 0 : Math.Round(count * 100d / ratedFeedback.Count, 1)
                };
            })
            .ToList();

        var productRatings = await feedbackQuery
            .Where(feedback => feedback.DanhGia.HasValue && feedback.MaSP.HasValue)
            .GroupBy(feedback => new { feedback.MaSP, Name = feedback.Product!.TenSP })
            .Select(group => new CrmProductRatingViewModel
            {
                Name = group.Key.Name,
                Count = group.Count(),
                Average = group.Average(feedback => feedback.DanhGia!.Value)
            })
            .Where(product => product.Count > 0)
            .ToListAsync();
        model.TopProducts = productRatings.OrderByDescending(product => product.Average)
            .ThenByDescending(product => product.Count).Take(5).ToList();
        model.LowestProducts = productRatings.OrderBy(product => product.Average)
            .ThenByDescending(product => product.Count).Take(5).ToList();
        model.MonthlyRatings = ratedFeedback
            .GroupBy(item => new { item.NgayGui.Year, item.NgayGui.Month })
            .OrderBy(group => group.Key.Year).ThenBy(group => group.Key.Month)
            .Select(group => new CrmMonthlyRatingViewModel
            {
                Month = $"{group.Key.Month:00}/{group.Key.Year}",
                Count = group.Count(),
                Average = Math.Round(group.Average(item => item.DanhGia!.Value), 1)
            })
            .ToList();

        var surveys = await _context.Surveys.AsNoTracking()
            .OrderByDescending(survey => survey.NgayBatDau)
            .Select(survey => new
            {
                survey.MaKhaoSat,
                survey.TieuDe,
                TargetCount = survey.DoiTuong == "TatCa"
                    ? _context.Customers.Count()
                    : survey.AudienceCustomers.Count(),
                ResponseCount = survey.Responses.Count(response =>
                    response.NgayHoanThanh >= start && response.NgayHoanThanh < endExclusive)
            })
            .ToListAsync();
        model.Surveys = surveys.Select(survey => new CrmSurveyParticipationViewModel
        {
            Id = survey.MaKhaoSat,
            Title = survey.TieuDe,
            TargetCount = survey.TargetCount,
            ResponseCount = survey.ResponseCount,
            Percentage = survey.TargetCount == 0 ? 0
                : Math.Round(survey.ResponseCount * 100d / survey.TargetCount, 1)
        }).ToList();

        ViewData["Title"] = "Thống kê";
        return View(model);
    }

    [HttpGet("InvoiceDetails/{id:int}")]
    public async Task<IActionResult> InvoiceDetails(int id)
    {
        if (User.IsInRole("CRM"))
            return Forbid();

        var order = await _context.Orders.AsNoTracking()
            .Where(item => item.MaHD == id
                && (item.TrangThai == OrderStatuses.Completed
                    || item.TrangThai == OrderStatuses.LegacyCompleted
                    || item.TrangThai == OrderStatuses.Cancelled))
            .Select(item => new OrderDetailViewModel
            {
                MaHD = item.MaHD,
                NgayTao = item.NgayTao,
                TrangThai = item.TrangThai,
                HoTenNguoiNhan = item.HoTenNguoiNhan,
                TongTien = item.TongTien,
                Details = item.OrderDetails.Select(detail => new OrderDetailLineViewModel
                {
                    TenSP = detail.Product != null ? detail.Product.TenSP : "Sản phẩm",
                    KichCo = detail.Variant != null ? detail.Variant.KichCo : "—",
                    SoLuong = detail.SoLuong,
                    GiaBan = detail.GiaBan,
                    ThanhTien = detail.ThanhTien,
                    Toppings = detail.Toppings
                        .Select(topping => new OrderToppingLineViewModel
                        {
                            TenSP = topping.ToppingProduct != null ? topping.ToppingProduct.TenSP : "Topping",
                            GiaBan = topping.GiaBan
                        })
                        .ToList()
                }).ToList()
            })
            .SingleOrDefaultAsync();

        return order == null ? NotFound() : PartialView("_InvoiceDetails", order);
    }

    [HttpGet("ExportExcel")]
    public async Task<IActionResult> ExportExcel(
        string? tab = null,
        string period = "30days",
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? year = null,
        string financePeriod = "quarter",
        DateTime? invoiceFromDate = null,
        DateTime? invoiceToDate = null,
        string invoiceSortOrder = "desc",
        string productMetric = "revenue",
        string? productCategory = null,
        string financeSection = "periods",
        string? periodType = null,
        int? month = null,
        int? quarter = null,
        string? invoiceStatus = null,
        string? invoiceSortBy = null,
        string[]? sections = null)
    {
        tab ??= User.IsInRole("CRM") ? "customers" : "finance";
        if (User.IsInRole("CRM") && string.Equals(tab, "finance", StringComparison.OrdinalIgnoreCase))
            return Forbid();
        var model = await GetExportModelAsync(tab, period, fromDate, toDate, year, financePeriod, invoiceFromDate, invoiceToDate, invoiceSortOrder, productMetric, productCategory, financeSection, periodType, month, quarter, invoiceStatus, invoiceSortBy);
        if (model == null)
            return BadRequest("Bộ lọc báo cáo không hợp lệ.");
        var selectedSections = NormalizeReportSections(sections);
        if (tab == "finance" && selectedSections.Count == 0)
            return BadRequest("Vui lòng chọn ít nhất một phần báo cáo.");
        model.SelectedReportSections = selectedSections;

        return File(
            StatisticsReportExporter.ExportExcel(model),
            StatisticsReportExporter.ExcelContentType,
            StatisticsReportExporter.GetFileName(model, "xlsx"));
    }

    [HttpGet("ExportPdf")]
    public async Task<IActionResult> ExportPdf(
        string? tab = null,
        string period = "30days",
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? year = null,
        string financePeriod = "quarter",
        DateTime? invoiceFromDate = null,
        DateTime? invoiceToDate = null,
        string invoiceSortOrder = "desc",
        string productMetric = "revenue",
        string? productCategory = null,
        string financeSection = "periods",
        string? periodType = null,
        int? month = null,
        int? quarter = null,
        string? invoiceStatus = null,
        string? invoiceSortBy = null,
        string[]? sections = null)
    {
        tab ??= User.IsInRole("CRM") ? "customers" : "finance";
        if (User.IsInRole("CRM") && string.Equals(tab, "finance", StringComparison.OrdinalIgnoreCase))
            return Forbid();
        var model = await GetExportModelAsync(tab, period, fromDate, toDate, year, financePeriod, invoiceFromDate, invoiceToDate, invoiceSortOrder, productMetric, productCategory, financeSection, periodType, month, quarter, invoiceStatus, invoiceSortBy);
        if (model == null)
            return BadRequest("Bộ lọc báo cáo không hợp lệ.");
        var selectedSections = NormalizeReportSections(sections);
        if (tab == "finance" && selectedSections.Count == 0)
            return BadRequest("Vui lòng chọn ít nhất một phần báo cáo.");
        model.SelectedReportSections = selectedSections;

        return File(
            StatisticsReportExporter.ExportPdf(model),
            StatisticsReportExporter.PdfContentType,
            StatisticsReportExporter.GetFileName(model, "pdf"));
    }

    [HttpGet("PrintPreview")]
    public async Task<IActionResult> PrintPreview(
        string? tab = null,
        string period = "30days",
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? year = null,
        string financePeriod = "quarter",
        DateTime? invoiceFromDate = null,
        DateTime? invoiceToDate = null,
        string invoiceSortOrder = "desc",
        string productMetric = "revenue",
        string? productCategory = null,
        string financeSection = "periods",
        string? periodType = null,
        int? month = null,
        int? quarter = null,
        string? invoiceStatus = null,
        string? invoiceSortBy = null)
    {
        tab ??= User.IsInRole("CRM") ? "customers" : "finance";
        if (User.IsInRole("CRM") && string.Equals(tab, "finance", StringComparison.OrdinalIgnoreCase))
            return Forbid();
        var model = await GetExportModelAsync(tab, period, fromDate, toDate, year, financePeriod, invoiceFromDate, invoiceToDate, invoiceSortOrder, productMetric, productCategory, financeSection, periodType, month, quarter, invoiceStatus, invoiceSortBy);
        if (model == null)
            return BadRequest("Bộ lọc báo cáo không hợp lệ.");

        return View("PrintPreview", model);
    }

    private async Task<CrmStatisticsViewModel?> GetExportModelAsync(
        string tab,
        string period,
        DateTime? fromDate,
        DateTime? toDate,
        int? year,
        string financePeriod,
        DateTime? invoiceFromDate = null,
        DateTime? invoiceToDate = null,
        string invoiceSortOrder = "desc",
        string productMetric = "revenue",
        string? productCategory = null,
        string financeSection = "periods",
        string? periodType = null,
        int? month = null,
        int? quarter = null,
        string? invoiceStatus = null,
        string? invoiceSortBy = null)
    {
        var result = await Index(tab, period, fromDate, toDate, year, financePeriod, invoiceFromDate, invoiceToDate, invoiceSortOrder, productMetric, productCategory, financeSection, periodType, month, quarter, invoiceStatus, invoiceSortBy);
        if (result is ViewResult view
            && view.Model is CrmStatisticsViewModel model
            && model.RangeIsValid)
        {
            model.ReportGeneratedAt = DateTime.Now;
            model.ReportCode = $"TK-{model.ReportGeneratedAt:yyyyMMdd-HHmmss}";
            model.ReportGeneratedBy = User.Identity?.Name ?? "Quản trị viên";
            return model;
        }

        return null;
    }

    private static List<string> NormalizeReportSections(string[]? sections)
    {
        string[] validSections = ["profit", "product", "staff", "invoice"];
        if (sections == null)
            return [];

        return sections
            .SelectMany(section => (section ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(section => validSections.Contains(section, StringComparer.OrdinalIgnoreCase))
            .Select(section => section.ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    [HttpGet("RedesignMonthlyData")]
    public async Task<IActionResult> RedesignMonthlyData(int? year = null, string period = "month")
    {
        if (User.IsInRole("CRM"))
            return Forbid();

        var availableYears = await GetAvailableFinanceYearsAsync();
        var targetYear = year.HasValue && availableYears.Contains(year.Value)
            ? year.Value
            : availableYears.FirstOrDefault(DateTime.Today.Year);
        var normalizedPeriod = string.Equals(period, "quarter", StringComparison.OrdinalIgnoreCase)
            ? "quarter"
            : "month";

        var rows = await BuildRedesignFinanceRowsAsync(targetYear, normalizedPeriod);
        return Json(new
        {
            year = targetYear,
            period = normalizedPeriod,
            rows
        });
    }

    [HttpGet("RedesignBreakdownData")]
    public async Task<IActionResult> RedesignBreakdownData(int? year = null, string target = "product", string period = "quarter")
    {
        if (User.IsInRole("CRM"))
            return Forbid();

        var availableYears = await GetAvailableFinanceYearsAsync();
        var targetYear = year.HasValue && availableYears.Contains(year.Value)
            ? year.Value
            : availableYears.FirstOrDefault(DateTime.Today.Year);
        var normalizedTarget = string.Equals(target, "category", StringComparison.OrdinalIgnoreCase)
            ? "category"
            : "product";
        var normalizedPeriod = string.Equals(period, "month", StringComparison.OrdinalIgnoreCase)
            ? "month"
            : "quarter";

        var result = await BuildRedesignBreakdownAsync(targetYear, normalizedTarget, normalizedPeriod);
        return Json(result);
    }

    [HttpGet("RedesignDailyData")]
    public async Task<IActionResult> RedesignDailyData(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (User.IsInRole("CRM"))
            return Forbid();

        var start = (fromDate ?? DateTime.Today.AddDays(-29)).Date;
        var end = (toDate ?? DateTime.Today).Date;
        if (start > end)
            return BadRequest("Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.");

        var result = await BuildDailyBreakdownAsync(start, end);
        return Json(result);
    }

    private async Task PopulateFinancialStatisticsAsync(CrmStatisticsViewModel model, int year, bool yearSpecified = true)
    {
        var isCustomRange = model.Period == "custom";
        var isYearComparison = !isCustomRange && model.FinancePeriod == "year";
        var completedStatuses = new[] { OrderStatuses.Completed, OrderStatuses.LegacyCompleted };
        var yearStart = new DateTime(year, 1, 1);
        var yearEnd = yearStart.AddYears(1);

        var rangeStart = model.FromDate.Date;
        var rangeEnd = model.ToDate.Date.AddDays(1);

        var firstReportYear = isYearComparison ? Math.Max(2000, year - 2) : year;
        var reportStart = isYearComparison ? new DateTime(firstReportYear, 1, 1) : rangeStart;
        var reportEnd = isYearComparison ? yearEnd : rangeEnd;

        var periodOrders = _context.Orders.AsNoTracking()
            .Where(order =>
                completedStatuses.Contains(order.TrangThai)
                && order.NgayTao >= reportStart
                && order.NgayTao < reportEnd);

        var selectedOrders = periodOrders.Where(order => order.NgayTao >= rangeStart && order.NgayTao < rangeEnd);

        model.CompletedInvoiceCount = await selectedOrders.CountAsync();
        model.TotalCompletedRevenue = await selectedOrders
            .SumAsync(order => (decimal?)order.TongTien) ?? 0m;

        var approvedPurchases = _context.Purchases.AsNoTracking()
            .Where(purchase => purchase.TrangThai == "Đã duyệt"
                && (purchase.NgayDuyet ?? purchase.NgayNhap) >= rangeStart
                && (purchase.NgayDuyet ?? purchase.NgayNhap) < rangeEnd);
        model.TotalApprovedPurchases = await approvedPurchases
            .SumAsync(purchase => (decimal?)purchase.TongTien) ?? 0m;
        model.RevenueMinusPurchases = model.TotalCompletedRevenue - model.TotalApprovedPurchases;

        var currentRangeDays = Math.Max(1, (rangeEnd - rangeStart).Days);
        var previousRangeStart = rangeStart.AddDays(-currentRangeDays);
        var previousRangeEnd = rangeStart;
        model.PreviousRevenue = await _context.Orders.AsNoTracking()
            .Where(order => completedStatuses.Contains(order.TrangThai)
                && order.NgayTao >= previousRangeStart
                && order.NgayTao < previousRangeEnd)
            .SumAsync(order => (decimal?)order.TongTien) ?? 0m;
        model.PreviousPurchases = await _context.Purchases.AsNoTracking()
            .Where(purchase => purchase.TrangThai == "Đã duyệt"
                && (purchase.NgayDuyet ?? purchase.NgayNhap) >= previousRangeStart
                && (purchase.NgayDuyet ?? purchase.NgayNhap) < previousRangeEnd)
            .SumAsync(purchase => (decimal?)purchase.TongTien) ?? 0m;
        model.HasPreviousRevenueData = model.PreviousRevenue > 0m;
        model.HasPreviousPurchaseData = model.PreviousPurchases > 0m;
        model.HasPreviousPeriodData = model.HasPreviousRevenueData || model.HasPreviousPurchaseData;

        var invStart = model.InvoicePeriodType switch
        {
            "month" => new DateTime(year, model.InvoiceMonth, 1),
            "quarter" when model.InvoiceQuarter == 0 => yearStart,
            "quarter" => new DateTime(year, ((model.InvoiceQuarter - 1) * 3) + 1, 1),
            "year" => yearStart,
            _ => rangeStart
        };
        var invEndExclusive = model.InvoicePeriodType switch
        {
            "month" => invStart.AddMonths(1),
            "quarter" when model.InvoiceQuarter == 0 => yearEnd,
            "quarter" => invStart.AddMonths(3),
            "year" => yearEnd,
            _ => rangeEnd
        };
        model.InvoiceFromDate = invStart;
        model.InvoiceToDate = invEndExclusive.AddDays(-1);
        var rangeOrdersQuery = _context.Orders.AsNoTracking()
            .Where(order => order.NgayTao >= invStart && order.NgayTao < invEndExclusive);
        rangeOrdersQuery = rangeOrdersQuery.Where(order =>
            order.TrangThai == OrderStatuses.Completed
            || order.TrangThai == OrderStatuses.LegacyCompleted
            || order.TrangThai == OrderStatuses.Cancelled);
        rangeOrdersQuery = model.InvoiceStatus switch
        {
            "completed" => rangeOrdersQuery.Where(order =>
                order.TrangThai == OrderStatuses.Completed || order.TrangThai == OrderStatuses.LegacyCompleted),
            "cancelled" => rangeOrdersQuery.Where(order => order.TrangThai == OrderStatuses.Cancelled),
            _ => rangeOrdersQuery
        };

        model.RangeInvoiceCount = await rangeOrdersQuery.CountAsync();
        model.RangeTotalRevenue = await rangeOrdersQuery.SumAsync(order => (decimal?)order.TongTien) ?? 0m;

        var statusTotals = await _context.Orders.AsNoTracking()
            .Where(order => order.NgayTao >= invStart && order.NgayTao < invEndExclusive
                && (order.TrangThai == OrderStatuses.Completed
                    || order.TrangThai == OrderStatuses.LegacyCompleted
                    || order.TrangThai == OrderStatuses.Cancelled))
            .GroupBy(order => order.TrangThai == OrderStatuses.Cancelled ? "cancelled" : "completed")
            .Select(group => new
            {
                Key = group.Key,
                InvoiceCount = group.Count(),
                Revenue = group.Sum(order => order.TongTien)
            })
            .ToListAsync();
        var totalStatusValue = statusTotals.Sum(item => item.Revenue);
        model.InvoiceStatusBreakdown = new[]
        {
            new { Key = "completed", Label = "Hoàn thành" },
            new { Key = "cancelled", Label = "Đã hủy" }
        }
        .Select(status =>
        {
            var totals = statusTotals.FirstOrDefault(item => item.Key == status.Key);
            return new InvoiceStatusSummaryViewModel
            {
                Key = status.Key,
                Label = status.Label,
                InvoiceCount = totals?.InvoiceCount ?? 0,
                Revenue = totals?.Revenue ?? 0m,
                PercentageOfValue = totalStatusValue <= 0m || totals == null
                    ? 0m
                    : Math.Round(totals.Revenue * 100m / totalStatusValue, 1)
            };
        })
        .ToList();

        var sortedRangeOrders = model.InvoiceSortBy switch
        {
            "date-asc" => rangeOrdersQuery.OrderBy(order => order.NgayTao).ThenBy(order => order.MaHD),
            "month-asc" => rangeOrdersQuery.OrderBy(order => order.NgayTao.Month).ThenByDescending(order => order.NgayTao),
            "quarter-asc" => rangeOrdersQuery.OrderBy(order => ((order.NgayTao.Month - 1) / 3) + 1).ThenByDescending(order => order.NgayTao),
            "total-asc" => rangeOrdersQuery.OrderBy(order => order.TongTien).ThenByDescending(order => order.NgayTao),
            "total-desc" => rangeOrdersQuery.OrderByDescending(order => order.TongTien).ThenByDescending(order => order.NgayTao),
            _ => rangeOrdersQuery.OrderByDescending(order => order.NgayTao).ThenByDescending(order => order.MaHD)
        };

        model.InvoicesInRange = await sortedRangeOrders
            .Select(order => new InvoiceStatisticsItemViewModel
            {
                MaHD = order.MaHD,
                HoTenNguoiNhan = order.HoTenNguoiNhan,
                SdtNguoiNhan = order.SdtNguoiNhan,
                StaffName = order.StaffMember == null ? "—" : order.StaffMember.HoVaDem + " " + order.StaffMember.Ten,
                NgayTao = order.NgayTao,
                TongTien = order.TongTien,
                TrangThai = order.TrangThai,
                PhuongThucThanhToan = order.PhuongThucThanhToan
            })
            .ToListAsync();

        if (model.InvoicePeriodType == "month")
        {
            var weeklyTotals = await rangeOrdersQuery
                .GroupBy(order => order.NgayTao.Day <= 7 ? 1
                    : order.NgayTao.Day <= 14 ? 2
                    : order.NgayTao.Day <= 21 ? 3 : 4)
                .Select(group => new
                {
                    Period = group.Key,
                    InvoiceCount = group.Count(),
                    Revenue = group.Sum(order => order.TongTien)
                })
                .ToListAsync();
            model.InvoicePeriodBuckets = Enumerable.Range(1, 4)
                .Select(week =>
                {
                    var totals = weeklyTotals.FirstOrDefault(item => item.Period == week);
                    return new InvoicePeriodBucketViewModel
                    {
                        Label = $"Tuần {week}",
                        InvoiceCount = totals?.InvoiceCount ?? 0,
                        Revenue = totals?.Revenue ?? 0m
                    };
                })
                .ToList();
        }
        else if (model.InvoicePeriodType == "quarter")
        {
            var monthlyTotals = await rangeOrdersQuery
                .GroupBy(order => order.NgayTao.Month)
                .Select(group => new
                {
                    Period = group.Key,
                    InvoiceCount = group.Count(),
                    Revenue = group.Sum(order => order.TongTien)
                })
                .ToListAsync();
            var firstMonth = model.InvoiceQuarter == 0 ? 1 : ((model.InvoiceQuarter - 1) * 3) + 1;
            var monthCount = model.InvoiceQuarter == 0 ? 12 : 3;
            model.InvoicePeriodBuckets = Enumerable.Range(firstMonth, monthCount)
                .Select(month =>
                {
                    var totals = monthlyTotals.FirstOrDefault(item => item.Period == month);
                    return new InvoicePeriodBucketViewModel
                    {
                        Label = $"Tháng {month}",
                        InvoiceCount = totals?.InvoiceCount ?? 0,
                        Revenue = totals?.Revenue ?? 0m
                    };
                })
                .ToList();
        }
        else if (model.InvoicePeriodType == "year")
        {
            var monthlyTotals = await rangeOrdersQuery
                .GroupBy(order => order.NgayTao.Month)
                .Select(group => new
                {
                    Period = group.Key,
                    InvoiceCount = group.Count(),
                    Revenue = group.Sum(order => order.TongTien)
                })
                .ToListAsync();
            model.InvoicePeriodBuckets = Enumerable.Range(1, 12)
                .Select(month =>
                {
                    var totals = monthlyTotals.FirstOrDefault(item => item.Period == month);
                    return new InvoicePeriodBucketViewModel
                    {
                        Label = $"T{month}",
                        InvoiceCount = totals?.InvoiceCount ?? 0,
                        Revenue = totals?.Revenue ?? 0m
                    };
                })
                .ToList();
        }
        else
        {
            var monthlyTotals = await rangeOrdersQuery
                .GroupBy(order => new { order.NgayTao.Year, order.NgayTao.Month })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    InvoiceCount = group.Count(),
                    Revenue = group.Sum(order => order.TongTien)
                })
                .OrderBy(item => item.Year)
                .ThenBy(item => item.Month)
                .ToListAsync();
            model.InvoicePeriodBuckets = monthlyTotals
                .Select(item => new InvoicePeriodBucketViewModel
                {
                    Label = $"{item.Month:00}/{item.Year}",
                    InvoiceCount = item.InvoiceCount,
                    Revenue = item.Revenue
                })
                .ToList();
        }

        var purchasesForPeriods = _context.Purchases.AsNoTracking()
            .Where(purchase => purchase.TrangThai == "Đã duyệt"
                && (purchase.NgayDuyet ?? purchase.NgayNhap) >= reportStart
                && (purchase.NgayDuyet ?? purchase.NgayNhap) < reportEnd);
        Dictionary<int, decimal> revenueByPeriod;
        Dictionary<int, decimal> purchasesByPeriod;
        if (isCustomRange)
        {
            revenueByPeriod = new Dictionary<int, decimal>
            {
                [0] = await periodOrders.SumAsync(order => (decimal?)order.TongTien) ?? 0m
            };
            purchasesByPeriod = new Dictionary<int, decimal>
            {
                [0] = await purchasesForPeriods.SumAsync(purchase => (decimal?)purchase.TongTien) ?? 0m
            };
        }
        else if (model.FinancePeriod == "month")
        {
            revenueByPeriod = await periodOrders
                .GroupBy(order => order.NgayTao.Month)
                .Select(group => new { Period = group.Key, Amount = group.Sum(order => order.TongTien) })
                .ToDictionaryAsync(item => item.Period, item => item.Amount);
            purchasesByPeriod = await purchasesForPeriods
                .GroupBy(purchase => (purchase.NgayDuyet ?? purchase.NgayNhap)!.Value.Month)
                .Select(group => new { Period = group.Key, Amount = group.Sum(purchase => purchase.TongTien ?? 0m) })
                .ToDictionaryAsync(item => item.Period, item => item.Amount);
        }
        else if (model.FinancePeriod == "quarter")
        {
            revenueByPeriod = await periodOrders
                .GroupBy(order => ((order.NgayTao.Month - 1) / 3) + 1)
                .Select(group => new { Period = group.Key, Amount = group.Sum(order => order.TongTien) })
                .ToDictionaryAsync(item => item.Period, item => item.Amount);
            purchasesByPeriod = await purchasesForPeriods
                .GroupBy(purchase => ((((purchase.NgayDuyet ?? purchase.NgayNhap)!.Value.Month - 1) / 3) + 1))
                .Select(group => new { Period = group.Key, Amount = group.Sum(purchase => purchase.TongTien ?? 0m) })
                .ToDictionaryAsync(item => item.Period, item => item.Amount);
        }
        else
        {
            revenueByPeriod = await periodOrders
                .GroupBy(order => order.NgayTao.Year)
                .Select(group => new { Period = group.Key, Amount = group.Sum(order => order.TongTien) })
                .ToDictionaryAsync(item => item.Period, item => item.Amount);
            purchasesByPeriod = await purchasesForPeriods
                .GroupBy(purchase => (purchase.NgayDuyet ?? purchase.NgayNhap)!.Value.Year)
                .Select(group => new { Period = group.Key, Amount = group.Sum(purchase => purchase.TongTien ?? 0m) })
                .ToDictionaryAsync(item => item.Period, item => item.Amount);
        }

        var periods = isCustomRange
            ? new[] { (0, $"{model.FromDate:dd/MM/yyyy} – {model.ToDate:dd/MM/yyyy}") }.AsEnumerable()
            : model.FinancePeriod switch
        {
            "month" => Enumerable.Range(1, 12).Select(month => (month, $"Tháng {month}")),
            "year" => Enumerable.Range(firstReportYear, year - firstReportYear + 1)
                .Select(reportYear => (reportYear, reportYear.ToString())),
            _ => Enumerable.Range(1, 4).Select(quarter => (quarter, $"Quý {quarter}"))
        };
        model.FinancialPeriods = periods
            .Select(period => new FinancePeriodViewModel
            {
                Label = period.Item2,
                Revenue = revenueByPeriod.GetValueOrDefault(period.Item1),
                Purchases = purchasesByPeriod.GetValueOrDefault(period.Item1)
            })
            .ToList();

        var firstStaffReportYear = Math.Max(2000, year - 2);
        model.StaffReportYears = isCustomRange
            ? new List<int> { 0 }
            : isYearComparison
                ? Enumerable.Range(firstStaffReportYear, year - firstStaffReportYear + 1).ToList()
                : new List<int> { year };
        var staffRangeStart = isYearComparison ? new DateTime(model.StaffReportYears[0], 1, 1) : rangeStart;
        var staffRangeEnd = isYearComparison ? yearEnd : rangeEnd;
        var staffSales = await _context.Orders.AsNoTracking()
            .Where(order => order.MaNV.HasValue
                && completedStatuses.Contains(order.TrangThai)
                && order.NgayTao >= staffRangeStart
                && order.NgayTao < staffRangeEnd)
            .GroupBy(order => new
            {
                StaffId = order.MaNV!.Value,
                Year = isCustomRange ? 0 : order.NgayTao.Year
            })
            .Select(group => new
            {
                group.Key.StaffId,
                group.Key.Year,
                Revenue = group.Sum(order => order.TongTien),
                OrderCount = group.Count()
            })
            .ToListAsync();
        var unassignedSales = await _context.Orders.AsNoTracking()
            .Where(order => !order.MaNV.HasValue
                && completedStatuses.Contains(order.TrangThai)
                && order.NgayTao >= staffRangeStart
                && order.NgayTao < staffRangeEnd)
            .GroupBy(order => isCustomRange ? 0 : order.NgayTao.Year)
            .Select(group => new
            {
                Year = group.Key,
                Revenue = group.Sum(order => order.TongTien),
                OrderCount = group.Count()
            })
            .ToDictionaryAsync(item => item.Year);
        var staffRevenueLookup = staffSales.ToDictionary(
            item => (item.StaffId, item.Year),
            item => item.Revenue);
        var staffOrderCountLookup = staffSales.ToDictionary(
            item => (item.StaffId, item.Year),
            item => item.OrderCount);
        var staffMembers = await _context.StaffMembers.AsNoTracking()
            .OrderBy(staff => staff.HoVaDem)
            .ThenBy(staff => staff.Ten)
            .Select(staff => new { staff.MaNV, staff.HoVaDem, staff.Ten })
            .ToListAsync();
        model.StaffRevenue = staffMembers.Select(staff => new StaffRevenueViewModel
        {
            Name = $"{staff.HoVaDem} {staff.Ten}",
            RevenueByYear = model.StaffReportYears.ToDictionary(
                reportYear => reportYear,
                reportYear => staffRevenueLookup.GetValueOrDefault((staff.MaNV, reportYear))),
            OrderCountByYear = model.StaffReportYears.ToDictionary(
                reportYear => reportYear,
                reportYear => staffOrderCountLookup.GetValueOrDefault((staff.MaNV, reportYear)))
        }).ToList();
        model.StaffRevenue.Add(new StaffRevenueViewModel
        {
            Name = "Chưa gán",
            RevenueByYear = model.StaffReportYears.ToDictionary(
                reportYear => reportYear,
                reportYear => unassignedSales.GetValueOrDefault(reportYear)?.Revenue ?? 0m),
            OrderCountByYear = model.StaffReportYears.ToDictionary(
                reportYear => reportYear,
                reportYear => unassignedSales.GetValueOrDefault(reportYear)?.OrderCount ?? 0)
        });
        model.StaffRevenue = model.StaffRevenue
            .OrderByDescending(staff => staff.Name == "Chưa gán" ? decimal.MinValue : staff.Total)
            .ToList();
        var unassignedStaff = model.StaffRevenue.First(staff => staff.Name == "Chưa gán");
        model.UnassignedStaffRevenue = unassignedStaff.Total;
        var staffRevenueTotal = model.StaffRevenue.Sum(staff => staff.Total);
        model.UnassignedStaffRevenuePercentage = staffRevenueTotal == 0m
            ? 0d
            : (double)(model.UnassignedStaffRevenue / staffRevenueTotal * 100m);
        var topStaff = model.StaffRevenue.FirstOrDefault(staff => staff.Name != "Chưa gán" && staff.Total > 0m);
        if (topStaff != null)
        {
            model.TopStaffName = topStaff.Name;
            model.TopStaffRevenue = topStaff.Total;
        }

        model.ProductCategories = await _context.Categories.AsNoTracking()
            .OrderBy(category => category.ThuTuHienThi)
            .ThenBy(category => category.TenLoaiSP)
            .Select(category => category.TenLoaiSP)
            .ToListAsync();

        var productSalesQuery = _context.OrderDetails.AsNoTracking()
            .Where(detail => detail.Order != null
                && completedStatuses.Contains(detail.Order.TrangThai)
                && detail.Order.NgayTao >= rangeStart
                && detail.Order.NgayTao < rangeEnd
                && detail.Product != null)
            .Where(detail => model.ProductCategory == null
                || detail.Product!.Category != null
                && detail.Product.Category.TenLoaiSP == model.ProductCategory);

        var productSales = await productSalesQuery
            .GroupBy(detail => new
            {
                detail.MaSP,
                Name = detail.Product!.TenSP,
                Period = isCustomRange
                    ? 0
                    : model.FinancePeriod == "month"
                        ? detail.Order!.NgayTao.Month
                        : model.FinancePeriod == "year"
                            ? detail.Order!.NgayTao.Year
                            : ((detail.Order!.NgayTao.Month - 1) / 3) + 1
            })
            .Select(group => new
            {
                group.Key.MaSP,
                group.Key.Name,
                group.Key.Period,
                Revenue = group.Sum(detail => detail.ThanhTien),
                Quantity = group.Sum(detail => detail.SoLuong)
            })
            .ToListAsync();
        var topProducts = productSales
            .GroupBy(item => new { item.MaSP, item.Name })
            .Select(group => new
            {
                group.Key.Name,
                RevenueByPeriod = group.ToDictionary(item => item.Period, item => item.Revenue),
                QuantityByPeriod = group.ToDictionary(item => item.Period, item => (decimal)item.Quantity),
                RevenueTotal = group.Sum(item => item.Revenue),
                QuantityTotal = group.Sum(item => item.Quantity)
            })
            .OrderByDescending(item => item.QuantityTotal)
            .ThenBy(item => item.Name)
            .Take(5)
            .ToList();
        model.ProductQuarterRevenue = topProducts
            .Select(group => new ProductQuarterRevenueViewModel
            {
                Name = group.Name,
                RevenueByQuarter = group.RevenueByPeriod,
                QuantityByQuarter = group.QuantityByPeriod
            })
            .ToList();

        var productPeriods = isCustomRange
            ? new[] { 0 }
            : model.FinancePeriod == "month"
                ? Enumerable.Range(1, 12).ToArray()
                : model.FinancePeriod == "year"
                    ? Enumerable.Range(Math.Max(2000, year - 2), year - Math.Max(2000, year - 2) + 1).ToArray()
                    : Enumerable.Range(1, 4).ToArray();
        model.ProductPeriodRankings = productPeriods
            .Select(period => new ProductPeriodRankingViewModel
            {
                Period = period,
                Label = isCustomRange
                    ? "Khoảng ngày"
                    : model.FinancePeriod == "month"
                        ? $"Tháng {period}"
                        : model.FinancePeriod == "year"
                            ? period.ToString()
                            : $"Quý {period}",
                Products = productSales
                    .Where(item => item.Period == period && item.Quantity > 0)
                    .OrderByDescending(item => item.Quantity)
                    .ThenBy(item => item.Name)
                    .Take(5)
                    .Select(item => new ProductPeriodRankItemViewModel
                    {
                        Name = item.Name,
                        Quantity = item.Quantity,
                        Revenue = item.Revenue
                    })
                    .ToList()
            })
            .ToList();
        model.StatisticsRows = topProducts
            .SelectMany(product => productPeriods
                .Select(period => new StatisticsTripleViewModel
                {
                    Row = product.Name,
                    Column = isCustomRange
                        ? "Khoảng thời gian"
                        : model.FinancePeriod == "month"
                            ? $"T{period}"
                            : model.FinancePeriod == "year"
                                ? period.ToString()
                                : $"Q{period}",
                    Value = model.ProductValueMode == "quantity"
                        ? product.QuantityByPeriod.GetValueOrDefault(period)
                        : product.RevenueByPeriod.GetValueOrDefault(period)
                }))
            .ToList();

        var availableYears = await GetAvailableFinanceYearsAsync();
        model.AvailableFinanceYears = availableYears;
        var panelYear = yearSpecified
            ? year
            : await ResolveDefaultPanelYearAsync(year, availableYears);
        model.MonthlyPanelYear = panelYear;
        model.MonthlyPanelPeriod = "month";
        model.MonthlyPanelRows = await BuildRedesignFinanceRowsAsync(panelYear, "month");
        model.QuarterlyBreakdown = await BuildRedesignBreakdownAsync(panelYear, "product", "quarter");
    }

    private async Task<List<int>> GetAvailableFinanceYearsAsync()
    {
        var completedStatuses = new[] { OrderStatuses.Completed, OrderStatuses.LegacyCompleted };
        var orderYears = await _context.Orders.AsNoTracking()
            .Where(order => completedStatuses.Contains(order.TrangThai))
            .Select(order => order.NgayTao.Year)
            .Distinct()
            .ToListAsync();
        var purchaseYears = await _context.Purchases.AsNoTracking()
            .Where(purchase => purchase.TrangThai == "Đã duyệt" && (purchase.NgayDuyet.HasValue || purchase.NgayNhap.HasValue))
            .Select(purchase => (purchase.NgayDuyet ?? purchase.NgayNhap)!.Value.Year)
            .Distinct()
            .ToListAsync();

        return orderYears
            .Concat(purchaseYears)
            .Append(DateTime.Today.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToList();
    }

    private async Task<int> ResolveDefaultPanelYearAsync(int fallbackYear, List<int> availableYears)
    {
        var completedStatuses = new[] { OrderStatuses.Completed, OrderStatuses.LegacyCompleted };
        var yearStart = new DateTime(fallbackYear, 1, 1);
        var yearEnd = yearStart.AddYears(1);
        var hasDataInFallback = await _context.Orders.AsNoTracking()
            .AnyAsync(order => completedStatuses.Contains(order.TrangThai)
                && order.NgayTao >= yearStart && order.NgayTao < yearEnd);
        if (hasDataInFallback)
            return fallbackYear;

        var hasPurchasesInFallback = await _context.Purchases.AsNoTracking()
            .AnyAsync(purchase => purchase.TrangThai == "Đã duyệt"
                && (purchase.NgayDuyet ?? purchase.NgayNhap) >= yearStart
                && (purchase.NgayDuyet ?? purchase.NgayNhap) < yearEnd);
        if (hasPurchasesInFallback)
            return fallbackYear;

        var latestOrderYear = await _context.Orders.AsNoTracking()
            .Where(order => completedStatuses.Contains(order.TrangThai))
            .Select(order => (int?)order.NgayTao.Year)
            .MaxAsync();
        return latestOrderYear ?? availableYears.FirstOrDefault(fallbackYear);
    }

    private async Task<List<RedesignFinanceRowViewModel>> BuildRedesignFinanceRowsAsync(int targetYear, string period)
    {
        var completedStatuses = new[] { OrderStatuses.Completed, OrderStatuses.LegacyCompleted };
        var yearStart = new DateTime(targetYear, 1, 1);
        var yearEnd = yearStart.AddYears(1);

        var monthlyRevenues = await _context.Orders.AsNoTracking()
            .Where(order => completedStatuses.Contains(order.TrangThai)
                && order.NgayTao >= yearStart && order.NgayTao < yearEnd)
            .GroupBy(order => order.NgayTao.Month)
            .Select(group => new { Month = group.Key, Amount = group.Sum(order => order.TongTien) })
            .ToDictionaryAsync(item => item.Month, item => item.Amount);

        var monthlyExpenses = await _context.Purchases.AsNoTracking()
            .Where(purchase => purchase.TrangThai == "Đã duyệt"
                && (purchase.NgayDuyet ?? purchase.NgayNhap) >= yearStart
                && (purchase.NgayDuyet ?? purchase.NgayNhap) < yearEnd)
            .GroupBy(purchase => (purchase.NgayDuyet ?? purchase.NgayNhap)!.Value.Month)
            .Select(group => new { Month = group.Key, Amount = group.Sum(purchase => purchase.TongTien ?? 0m) })
            .ToDictionaryAsync(item => item.Month, item => item.Amount);

        if (period == "quarter")
        {
            return Enumerable.Range(1, 4)
                .Select(quarter =>
                {
                    var startMonth = ((quarter - 1) * 3) + 1;
                    var revenue = Enumerable.Range(startMonth, 3).Sum(month => monthlyRevenues.GetValueOrDefault(month));
                    var expenses = Enumerable.Range(startMonth, 3).Sum(month => monthlyExpenses.GetValueOrDefault(month));
                    return new RedesignFinanceRowViewModel
                    {
                        Label = $"Quý {quarter:00}/{targetYear}",
                        ShortLabel = $"Q{quarter}",
                        Revenue = revenue,
                        Expenses = expenses
                    };
                })
                .ToList();
        }

        return Enumerable.Range(1, 12)
            .Select(month => new RedesignFinanceRowViewModel
            {
                Label = $"Tháng {month:00}/{targetYear}",
                ShortLabel = $"T{month}",
                Revenue = monthlyRevenues.GetValueOrDefault(month),
                Expenses = monthlyExpenses.GetValueOrDefault(month)
            })
            .ToList();
    }

    private async Task<RedesignBreakdownResultViewModel> BuildRedesignBreakdownAsync(int targetYear, string target, string period)
    {
        var completedStatuses = new[] { OrderStatuses.Completed, OrderStatuses.LegacyCompleted };
        var yearStart = new DateTime(targetYear, 1, 1);
        var yearEnd = yearStart.AddYears(1);
        var isMonth = period == "month";
        var isCategory = target == "category";

        var periodKeys = isMonth
            ? Enumerable.Range(1, 12).ToList()
            : Enumerable.Range(1, 4).ToList();
        var periodLabels = isMonth
            ? Enumerable.Range(1, 12).Select(m => $"T{m}").ToList()
            : Enumerable.Range(1, 4).Select(q => $"Quý {q}").ToList();

        var rawSales = await _context.OrderDetails.AsNoTracking()
            .Where(detail => detail.Order != null
                && completedStatuses.Contains(detail.Order.TrangThai)
                && detail.Order.NgayTao >= yearStart
                && detail.Order.NgayTao < yearEnd
                && detail.Product != null)
            .Select(detail => new
            {
                ProductId = detail.MaSP,
                ProductName = detail.Product!.TenSP,
                CategoryId = detail.Product!.MaLoaiSP,
                CategoryName = detail.Product!.Category != null ? detail.Product.Category.TenLoaiSP : "Khác",
                Period = isMonth ? detail.Order!.NgayTao.Month : ((detail.Order!.NgayTao.Month - 1) / 3) + 1,
                detail.ThanhTien,
                detail.SoLuong
            })
            .ToListAsync();

        var groupedItems = rawSales
            .GroupBy(item => new
            {
                Id = isCategory ? item.CategoryId : item.ProductId,
                Code = isCategory ? $"DM{item.CategoryId:D3}" : $"SP{item.ProductId:D3}",
                Name = isCategory ? item.CategoryName : item.ProductName
            })
            .Select(group =>
            {
                var cells = periodKeys.ToDictionary(
                    key => key,
                    key => new RedesignBreakdownCellViewModel
                    {
                        Revenue = group.Where(x => x.Period == key).Sum(x => x.ThanhTien),
                        Quantity = group.Where(x => x.Period == key).Sum(x => x.SoLuong)
                    });

                return new RedesignBreakdownItemViewModel
                {
                    Id = group.Key.Id,
                    Code = group.Key.Code,
                    Name = group.Key.Name,
                    Cells = cells,
                    TotalRevenue = group.Sum(x => x.ThanhTien),
                    TotalQuantity = group.Sum(x => x.SoLuong)
                };
            })
            .OrderByDescending(item => item.TotalRevenue)
            .ThenByDescending(item => item.TotalQuantity)
            .ThenBy(item => item.Name)
            .ToList();

        var periodTotals = periodKeys.ToDictionary(
            key => key,
            key => groupedItems.Sum(item => item.Cells.GetValueOrDefault(key)?.Revenue ?? 0m));

        var periodQuantityTotals = periodKeys.ToDictionary(
            key => key,
            key => groupedItems.Sum(item => item.Cells.GetValueOrDefault(key)?.Quantity ?? 0));

        return new RedesignBreakdownResultViewModel
        {
            Year = targetYear,
            Target = target,
            Period = period,
            PeriodKeys = periodKeys,
            PeriodLabels = periodLabels,
            Items = groupedItems,
            PeriodRevenueTotals = periodTotals,
            PeriodQuantityTotals = periodQuantityTotals,
            GrandTotalRevenue = groupedItems.Sum(item => item.TotalRevenue),
            GrandTotalQuantity = groupedItems.Sum(item => item.TotalQuantity)
        };
    }

    private async Task<DailyFinanceBreakdownResultViewModel> BuildDailyBreakdownAsync(DateTime start, DateTime end)
    {
        var completedStatuses = new[] { OrderStatuses.Completed, OrderStatuses.LegacyCompleted };
        var endExclusive = end.AddDays(1);

        var dailyOrders = await _context.Orders.AsNoTracking()
            .Where(order => completedStatuses.Contains(order.TrangThai)
                && order.NgayTao >= start && order.NgayTao < endExclusive)
            .GroupBy(order => order.NgayTao.Date)
            .Select(group => new
            {
                Date = group.Key,
                InvoiceCount = group.Count(),
                Revenue = group.Sum(order => order.TongTien)
            })
            .ToDictionaryAsync(item => item.Date);

        var dailyPurchases = await _context.Purchases.AsNoTracking()
            .Where(purchase => purchase.TrangThai == "Đã duyệt"
                && (purchase.NgayDuyet ?? purchase.NgayNhap) >= start
                && (purchase.NgayDuyet ?? purchase.NgayNhap) < endExclusive)
            .GroupBy(purchase => (purchase.NgayDuyet ?? purchase.NgayNhap)!.Value.Date)
            .Select(group => new
            {
                Date = group.Key,
                Expenses = group.Sum(purchase => purchase.TongTien ?? 0m)
            })
            .ToDictionaryAsync(item => item.Date, item => item.Expenses);

        var activeDates = dailyOrders.Keys
            .Concat(dailyPurchases.Keys)
            .Distinct()
            .OrderByDescending(date => date)
            .ToList();

        var days = activeDates
            .Select(date => new DailyFinanceBreakdownRowViewModel
            {
                DateLabel = date.ToString("dd/MM/yyyy"),
                InvoiceCount = dailyOrders.TryGetValue(date, out var ord) ? ord.InvoiceCount : 0,
                Revenue = dailyOrders.TryGetValue(date, out var ordRev) ? ordRev.Revenue : 0m,
                Expenses = dailyPurchases.GetValueOrDefault(date)
            })
            .ToList();

        return new DailyFinanceBreakdownResultViewModel
        {
            FromDate = start.ToString("dd/MM/yyyy"),
            ToDate = end.ToString("dd/MM/yyyy"),
            TotalInvoices = days.Sum(day => day.InvoiceCount),
            TotalRevenue = days.Sum(day => day.Revenue),
            TotalExpenses = days.Sum(day => day.Expenses),
            Days = days
        };
    }
}
