using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoffeeShop.Data;
using CoffeeShop.Data.Entities;
using CoffeeShop.Business.ViewModels;
using CoffeeShop.Business.Services;

namespace CoffeeShop.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,Staff,NhanVien,CRM")]
    public class DashboardController : Controller
    {
        private readonly CoffeeShopDbContext _context;

        public DashboardController(CoffeeShopDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? productYear = null)
        {
            var now = DateTime.Now;
            var today = DateTime.Today;
            var sevenDaysAgo = today.AddDays(-6);
            var tomorrow = today.AddDays(1);
            var thirtyDaysAgo = today.AddDays(-29);
            var viewModel = new AdminDashboardViewModel
            {
                TotalCustomerCount = await _context.Customers.CountAsync(),
                PendingReviewCount = await _context.Feedbacks.CountAsync(feedback =>
                    feedback.PhanHoiQuanTri == null || feedback.PhanHoiQuanTri == ""),
                PendingContactCount = await _context.ContactMessages.CountAsync(message => message.TrangThai == "Chưa xử lý"),
                ActiveSurveyCount = await _context.Surveys.CountAsync(survey =>
                    survey.NgayBatDau <= now && survey.NgayKetThuc >= now)
            };

            var customerRegistrations = await _context.Customers.AsNoTracking()
                .Where(customer => customer.NgayTao >= sevenDaysAgo && customer.NgayTao < tomorrow)
                .Select(customer => customer.NgayTao)
                .ToListAsync();
            for (var date = sevenDaysAgo; date <= today; date = date.AddDays(1))
            {
                var currentDate = date.Date;
                viewModel.CustomerTrend.Add(new DashboardCustomerTrendViewModel
                {
                    Date = date.ToString("dd/MM"),
                    CustomerCount = customerRegistrations.Count(registration => registration.Date == currentDate)
                });
            }

            var recentRatings = await _context.Feedbacks.AsNoTracking()
                .Where(feedback => feedback.NgayGui >= thirtyDaysAgo
                    && feedback.NgayGui < tomorrow
                    && feedback.DanhGia.HasValue)
                .GroupBy(feedback => feedback.DanhGia!.Value)
                .Select(group => new
                {
                    Rating = group.Key,
                    Count = group.Count(),
                    Average = group.Average(feedback => feedback.DanhGia!.Value)
                })
                .ToListAsync();
            viewModel.SatisfactionResponseCount = recentRatings.Sum(item => item.Count);
            viewModel.AverageSatisfaction = viewModel.SatisfactionResponseCount == 0
                ? null
                : (decimal)(recentRatings.Sum(item => item.Average * item.Count)
                    / viewModel.SatisfactionResponseCount);
            viewModel.SatisfactionRatings = Enumerable.Range(1, 5)
                .Select(rating => new DashboardRatingViewModel
                {
                    Rating = rating,
                    Count = recentRatings.FirstOrDefault(item => item.Rating == rating)?.Count ?? 0
                })
                .ToList();

            var activeSurveyData = await _context.Surveys.AsNoTracking()
                .Where(survey => survey.NgayBatDau <= now && survey.NgayKetThuc >= now)
                .OrderByDescending(survey => survey.NgayKetThuc)
                .Select(survey => new
                {
                    survey.TieuDe,
                    TargetCount = survey.DoiTuong == "TatCa"
                        ? _context.Customers.Count()
                        : survey.AudienceCustomers.Count(),
                    ResponseCount = survey.Responses.Count()
                })
                .ToListAsync();
            viewModel.SurveyParticipation = activeSurveyData
                .Take(5)
                .Select(survey => new DashboardSurveyParticipationViewModel
                {
                    Title = survey.TieuDe,
                    TargetCount = survey.TargetCount,
                    ResponseCount = survey.ResponseCount,
                    Percentage = survey.TargetCount == 0
                        ? 0
                        : Math.Round(survey.ResponseCount * 100d / survey.TargetCount, 1)
                })
                .ToList();

            if (User.IsInRole("Admin"))
            {
                var completedStatusesForRevenue = new[] { OrderStatuses.Completed, OrderStatuses.LegacyCompleted };
                var revenueYearStart = new DateTime(today.Year, 1, 1);
                var revenueYearEnd = revenueYearStart.AddYears(1);
                viewModel.TotalRevenue = await _context.Orders
                    .Where(order => completedStatusesForRevenue.Contains(order.TrangThai)
                        && order.NgayTao >= revenueYearStart
                        && order.NgayTao < revenueYearEnd)
                    .SumAsync(order => order.TongTien);
                viewModel.PendingOrderCount = await _context.Orders.CountAsync(order =>
                    order.TrangThai == OrderStatuses.WaitingForConfirmation);

                var completedStatuses = new[] { OrderStatuses.Completed, OrderStatuses.LegacyCompleted };
                var productSalesYears = await _context.OrderDetails.AsNoTracking()
                    .Where(detail => detail.Order != null
                        && completedStatuses.Contains(detail.Order.TrangThai)
                        && detail.Product != null)
                    .Select(detail => detail.Order!.NgayTao.Year)
                    .Distinct()
                    .OrderByDescending(year => year)
                    .ToListAsync();
                if (productSalesYears.Count == 0)
                {
                    productSalesYears.Add(today.Year);
                }

                var selectedYear = productYear
                    ?? (productSalesYears.Contains(today.Year) ? today.Year : productSalesYears[0]);
                if (selectedYear < 2000 || selectedYear > today.Year)
                {
                    ModelState.AddModelError(string.Empty, $"Năm phải nằm trong khoảng 2000 đến {today.Year}.");
                    selectedYear = productSalesYears[0];
                }
                else if (!productSalesYears.Contains(selectedYear))
                {
                    ModelState.AddModelError(string.Empty, "Vui lòng chọn năm có dữ liệu đơn hoàn thành.");
                    selectedYear = productSalesYears[0];
                }

                var yearStart = new DateTime(selectedYear, 1, 1);
                var yearEnd = yearStart.AddYears(1);
                var topSellingProducts = await _context.OrderDetails.AsNoTracking()
                    .Where(detail => detail.Order != null
                        && completedStatuses.Contains(detail.Order.TrangThai)
                        && detail.Product != null
                        && detail.Order.NgayTao >= yearStart
                        && detail.Order.NgayTao < yearEnd)
                    .GroupBy(detail => new { detail.MaSP, detail.Product!.TenSP })
                    .Select(group => new
                    {
                        ProductId = group.Key.MaSP,
                        ProductName = group.Key.TenSP,
                        Quantity = group.Sum(detail => detail.SoLuong),
                        Revenue = group.Sum(detail => detail.ThanhTien)
                    })
                    .OrderByDescending(product => product.Quantity)
                    .ThenByDescending(product => product.Revenue)
                    .Take(5)
                    .ToListAsync();

                var topProductIds = topSellingProducts.Select(product => product.ProductId).ToList();
                var quarterlySalesLookup = new Dictionary<(int ProductId, int Quarter), (int Quantity, decimal Revenue)>();
                if (topProductIds.Count > 0)
                {
                    var quarterlySales = await _context.OrderDetails.AsNoTracking()
                        .Where(detail => detail.Order != null
                            && completedStatuses.Contains(detail.Order.TrangThai)
                            && detail.Product != null
                            && topProductIds.Contains(detail.MaSP)
                            && detail.Order.NgayTao >= yearStart
                            && detail.Order.NgayTao < yearEnd)
                        .GroupBy(detail => new
                        {
                            detail.MaSP,
                            Quarter = ((detail.Order!.NgayTao.Month - 1) / 3) + 1
                        })
                        .Select(group => new
                        {
                            ProductId = group.Key.MaSP,
                            group.Key.Quarter,
                            Quantity = group.Sum(detail => detail.SoLuong),
                            Revenue = group.Sum(detail => detail.ThanhTien)
                        })
                        .ToListAsync();

                    foreach (var sales in quarterlySales)
                    {
                        quarterlySalesLookup[(sales.ProductId, sales.Quarter)] = (sales.Quantity, sales.Revenue);
                    }
                }

                viewModel.ProductSalesYear = selectedYear;
                viewModel.ProductSalesYears = productSalesYears;
                viewModel.TopSellingProducts = topSellingProducts.Select(product => new DashboardTopSellingProductViewModel
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    QuantitySold = product.Quantity,
                    TotalRevenue = product.Revenue,
                    QuarterlySales = Enumerable.Range(1, 4)
                        .Select(quarter => quarterlySalesLookup.TryGetValue((product.ProductId, quarter), out var sales)
                            ? new DashboardProductQuarterSalesViewModel
                            {
                                Quarter = quarter,
                                QuantitySold = sales.Quantity,
                                TotalRevenue = sales.Revenue
                            }
                            : new DashboardProductQuarterSalesViewModel { Quarter = quarter })
                        .ToList()
                }).ToList();
                viewModel.ProductSalesTotalQuantity = viewModel.TopSellingProducts.Sum(product => product.QuantitySold);
                viewModel.ProductSalesTopFiveRevenue = viewModel.TopSellingProducts.Sum(product => product.TotalRevenue);

                // Cơ cấu trạng thái đơn hàng: Chuẩn hóa đồng nhất 5 trạng thái theo đúng phân hệ Quản lý đơn hàng
                var allOrderStatuses = await _context.Orders.AsNoTracking()
                    .Select(order => order.TrangThai)
                    .ToListAsync();

                var canonicalStatuses = new[]
                {
                    new { Status = OrderStatuses.WaitingForConfirmation, Color = "#86590b" }, // Chờ xác nhận
                    new { Status = OrderStatuses.Confirmed,              Color = "#3f5681" }, // Đã xác nhận
                    new { Status = OrderStatuses.Delivering,             Color = "#755336" }, // Đang giao
                    new { Status = OrderStatuses.Completed,              Color = "#286541" }, // Hoàn thành (kể cả Hoàn tất)
                    new { Status = OrderStatuses.Cancelled,              Color = "#9a3e32" }  // Đã hủy
                };

                var statusCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                {
                    [OrderStatuses.WaitingForConfirmation] = 0,
                    [OrderStatuses.Confirmed] = 0,
                    [OrderStatuses.Delivering] = 0,
                    [OrderStatuses.Completed] = 0,
                    [OrderStatuses.Cancelled] = 0
                };

                foreach (var rawStatus in allOrderStatuses)
                {
                    var canonical = OrderStatuses.Canonicalize(rawStatus ?? string.Empty);
                    if (statusCounts.ContainsKey(canonical))
                    {
                        statusCounts[canonical]++;
                    }
                    else
                    {
                        statusCounts[OrderStatuses.WaitingForConfirmation]++;
                    }
                }

                viewModel.OrderStatusesList = canonicalStatuses
                    .Select(item => new DashboardOrderStatusViewModel
                    {
                        Status = item.Status,
                        Count = statusCounts[item.Status],
                        Color = item.Color
                    })
                    .ToList();

            }

            return View(viewModel);
        }
    }
}
