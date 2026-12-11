using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoffeeShop.Data;
using CoffeeShop.Business.ViewModels;
using CoffeeShop.Business.Services;

namespace CoffeeShop.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,Staff,NhanVien")]
    public class OrdersController : Controller
    {
        private readonly CoffeeShopDbContext _context;
        private readonly OrderManagementService _orderManagement;
        private readonly StaffMemberResolver _staffMemberResolver;

        public OrdersController(
            CoffeeShopDbContext context,
            OrderManagementService orderManagement,
            StaffMemberResolver staffMemberResolver)
        {
            _context = context;
            _orderManagement = orderManagement;
            _staffMemberResolver = staffMemberResolver;
        }

        public async Task<IActionResult> Index(
            string? status,
            int page = 1,
            int? trang = null,
            int pageSize = 10,
            int? id = null,
            bool hideDetail = false,
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? orderBy = "date",
            string? orderDirection = null)
        {
            page = trang ?? page;
            pageSize = pageSize is 10 or 20 or 50 ? pageSize : 10;
            orderBy = string.Equals(orderBy, "total", StringComparison.OrdinalIgnoreCase) ? "total" : "date";
            status = status == null ? null : OrderStatuses.Canonicalize(status);
            var oldestFirstStatus = status is OrderStatuses.WaitingForConfirmation
                or OrderStatuses.Confirmed
                or OrderStatuses.Delivering;
            orderDirection = string.Equals(orderDirection, "asc", StringComparison.OrdinalIgnoreCase)
                ? "asc"
                : string.Equals(orderDirection, "desc", StringComparison.OrdinalIgnoreCase)
                    ? "desc"
                    : oldestFirstStatus ? "asc" : "desc";
            var rawStatusCounts = await _context.Orders.AsNoTracking()
                .GroupBy(order => order.TrangThai)
                .Select(group => new { Status = group.Key, Count = group.Count() })
                .ToListAsync();
            var statusCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                [string.Empty] = rawStatusCounts.Sum(item => item.Count),
                [OrderStatuses.WaitingForConfirmation] = 0,
                [OrderStatuses.Confirmed] = 0,
                [OrderStatuses.Delivering] = 0,
                [OrderStatuses.Completed] = 0,
                [OrderStatuses.Cancelled] = 0
            };
            foreach (var item in rawStatusCounts)
            {
                var canonicalStatus = OrderStatuses.Canonicalize(item.Status ?? string.Empty);
                if (statusCounts.ContainsKey(canonicalStatus))
                {
                    statusCounts[canonicalStatus] += item.Count;
                }
            }

            var ordersQuery = _context.Orders.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(status))
            {
                ordersQuery = status == OrderStatuses.Completed
                    ? ordersQuery.Where(order => order.TrangThai == OrderStatuses.Completed
                        || order.TrangThai == OrderStatuses.LegacyCompleted)
                    : ordersQuery.Where(order => order.TrangThai == status);
            }

            search = search?.Trim();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var codeSearch = search.StartsWith("#HD", StringComparison.OrdinalIgnoreCase)
                    ? search.Substring(3)
                    : search.StartsWith("HD", StringComparison.OrdinalIgnoreCase)
                        ? search.Substring(2)
                        : search;
                var hasOrderId = int.TryParse(codeSearch, out var orderIdSearch);
                ordersQuery = ordersQuery.Where(order =>
                    order.HoTenNguoiNhan.Contains(search)
                    || order.SdtNguoiNhan.Contains(search)
                    || (hasOrderId && order.MaHD == orderIdSearch));
            }

            if (fromDate.HasValue != toDate.HasValue
                || (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date))
            {
                ModelState.AddModelError(string.Empty, "Vui lòng chọn khoảng ngày hợp lệ (từ ngày không lớn hơn đến ngày).");
            }
            else if (fromDate.HasValue && toDate.HasValue)
            {
                var rangeStart = fromDate.Value.Date;
                var rangeEnd = toDate.Value.Date.AddDays(1);
                ordersQuery = ordersQuery.Where(order =>
                    order.NgayTao >= rangeStart && order.NgayTao < rangeEnd);
            }

            var totalCount = await ordersQuery.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize)));
            var viewModel = new OrderListViewModel
            {
                SelectedStatus = status,
                SearchTerm = search ?? string.Empty,
                OrderBy = orderBy,
                OrderDirection = orderDirection,
                FromDate = fromDate?.Date,
                ToDate = toDate?.Date,
                StatusCounts = statusCounts,
                HideDetailPanel = hideDetail,
                Pagination = new PaginationViewModel
                {
                    PageNumber = page,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    PageParameter = "trang"
                },
                Orders = await (orderBy == "total"
                    ? orderDirection == "asc"
                        ? ordersQuery.OrderBy(order => order.TongTien).ThenByDescending(order => order.MaHD)
                        : ordersQuery.OrderByDescending(order => order.TongTien).ThenByDescending(order => order.MaHD)
                    : orderDirection == "asc"
                        ? ordersQuery.OrderBy(order => order.NgayTao).ThenByDescending(order => order.MaHD)
                        : ordersQuery.OrderByDescending(order => order.NgayTao).ThenByDescending(order => order.MaHD))
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(order => new OrderListItemViewModel
                    {
                        MaHD = order.MaHD,
                        HoTenNguoiNhan = order.HoTenNguoiNhan,
                        SdtNguoiNhan = order.SdtNguoiNhan,
                        EmailKhachHang = order.Customer != null ? order.Customer.Email : null,
                        DiaChiGiao = order.DiaChiGiao,
                        GhiChu = order.GhiChu,
                        NgayTao = order.NgayTao,
                        StatusEnteredAt = order.StatusHistory
                            .Where(history => history.TrangThai == order.TrangThai)
                            .OrderByDescending(history => history.ThoiGian)
                            .Select(history => (DateTime?)history.ThoiGian)
                            .FirstOrDefault(),
                        TamTinh = order.TamTinh,
                        TienGiamGia = order.TienGiamGia,
                        TongTien = order.TongTien,
                        PhuongThucThanhToan = order.PhuongThucThanhToan,
                        TrangThai = order.TrangThai,
                        LyDoHuy = order.LyDoHuy,
                        TotalItems = order.OrderDetails.Sum(d => d.SoLuong),
                        VoucherCode = order.Voucher != null ? order.Voucher.MaCode : null
                    })
                    .ToListAsync()
            };
            foreach (var order in viewModel.Orders)
            {
                order.TrangThai = OrderStatuses.Canonicalize(order.TrangThai);
            }

            if (hideDetail)
            {
                id = null;
            }
            else if (!id.HasValue)
            {
                id = viewModel.Orders.FirstOrDefault()?.MaHD;
            }

            if (id.HasValue)
            {
                viewModel.SelectedOrder = await _context.Orders
                    .AsNoTracking()
                    .Where(item => item.MaHD == id.Value)
                    .Select(item => new OrderDetailViewModel
                    {
                        MaHD = item.MaHD,
                        NgayTao = item.NgayTao,
                        TrangThai = item.TrangThai,
                        VoucherCode = item.Voucher != null ? item.Voucher.MaCode : null,
                        PhuongThucThanhToan = item.PhuongThucThanhToan,
                        NguoiXuLy = item.NguoiXuLy,
                        NgayCapNhat = item.NgayCapNhat,
                        LyDoHuy = item.LyDoHuy,
                        StatusHistory = item.StatusHistory
                            .OrderBy(history => history.ThoiGian)
                            .Select(history => new OrderStatusHistoryViewModel
                            {
                                TrangThai = history.TrangThai,
                                ThoiGian = history.ThoiGian,
                                NguoiXuLy = history.NguoiXuLy
                            })
                            .ToList(),
                        HoTenNguoiNhan = item.HoTenNguoiNhan,
                        SdtNguoiNhan = item.SdtNguoiNhan,
                        EmailKhachHang = item.Customer != null ? item.Customer.Email : null,
                        DiaChiGiao = item.DiaChiGiao,
                        GhiChu = item.GhiChu,
                        TamTinh = item.TamTinh,
                        TienGiamGia = item.TienGiamGia,
                        PhiGiao = item.PhiGiao,
                        TongTien = item.TongTien,
                        Details = item.OrderDetails.Select(detail => new OrderDetailLineViewModel
                        {
                            TenSP = detail.Product!.TenSP,
                            HinhAnh = detail.Product!.HinhAnh,
                            KichCo = detail.Variant!.KichCo,
                            SoLuong = detail.SoLuong,
                            GiaBan = detail.GiaBan,
                            ThanhTien = detail.ThanhTien,
                            Toppings = detail.Toppings
                                .Select(topping => new OrderToppingLineViewModel
                                {
                                    TenSP = topping.ToppingProduct!.TenSP,
                                    GiaBan = topping.GiaBan
                                })
                                .ToList()
                        }).ToList()
                    })
                    .SingleOrDefaultAsync();
                if (viewModel.SelectedOrder != null)
                {
                    viewModel.SelectedOrder.TrangThai = OrderStatuses.Canonicalize(viewModel.SelectedOrder.TrangThai);
                    foreach (var history in viewModel.SelectedOrder.StatusHistory)
                    {
                        history.TrangThai = OrderStatuses.Canonicalize(history.TrangThai);
                    }
                }
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(
            int orderId,
            int? selectedOrderId = null,
            string? status = null,
            int page = 1,
            int pageSize = 10,
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? orderBy = "date",
            string? orderDirection = "desc")
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
            {
                TempData["Error"] = $"Không tìm thấy đơn hàng #{orderId}.";
                return RedirectToIndex(selectedOrderId, status, page, pageSize, search, fromDate, toDate, orderBy, orderDirection);
            }

            var isTransfer = order.PhuongThucThanhToan.Contains("Transfer", StringComparison.OrdinalIgnoreCase)
                || order.PhuongThucThanhToan.Contains("Chuyển khoản", StringComparison.OrdinalIgnoreCase);
            if (order.TrangThai != OrderStatuses.WaitingForConfirmation || !isTransfer
                || order.PhuongThucThanhToan.Contains("Đã thanh toán", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Chỉ có thể xác nhận khoản chuyển khoản chưa thanh toán của đơn đang chờ xác nhận.";
                return RedirectToIndex(selectedOrderId, status, page, pageSize, search, fromDate, toDate, orderBy, orderDirection);
            }

            order.PhuongThucThanhToan = "Chuyển khoản (Đã thanh toán)";
            order.NguoiXuLy = User.Identity?.Name ?? "Quản trị viên";
            order.NgayCapNhat = DateTime.Now;
            await _context.SaveChangesAsync();
            TempData["UpdatedOrderId"] = order.MaHD;
            TempData["Success"] = $"Đã xác nhận thanh toán cho đơn hàng #HD{order.MaHD:D4}. Trạng thái đơn vẫn chờ xác nhận.";
            return RedirectToIndex(selectedOrderId, status, page, pageSize, search, fromDate, toDate, orderBy, orderDirection);
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Where(item => item.MaHD == id)
                .Select(item => new OrderDetailViewModel
                {
                    MaHD = item.MaHD,
                    NgayTao = item.NgayTao,
                    TrangThai = item.TrangThai,
                    VoucherCode = item.Voucher != null ? item.Voucher.MaCode : null,
                    PhuongThucThanhToan = item.PhuongThucThanhToan,
                    NguoiXuLy = item.NguoiXuLy,
                    NgayCapNhat = item.NgayCapNhat,
                    LyDoHuy = item.LyDoHuy,
                    HoTenNguoiNhan = item.HoTenNguoiNhan,
                    SdtNguoiNhan = item.SdtNguoiNhan,
                    EmailKhachHang = item.Customer != null ? item.Customer.Email : null,
                    DiaChiGiao = item.DiaChiGiao,
                    GhiChu = item.GhiChu,
                    TamTinh = item.TamTinh,
                    TienGiamGia = item.TienGiamGia,
                    PhiGiao = item.PhiGiao,
                    TongTien = item.TongTien,
                    Details = item.OrderDetails.Select(detail => new OrderDetailLineViewModel
                    {
                        TenSP = detail.Product!.TenSP,
                        HinhAnh = detail.Product!.HinhAnh,
                        KichCo = detail.Variant!.KichCo,
                        SoLuong = detail.SoLuong,
                        GiaBan = detail.GiaBan,
                        ThanhTien = detail.ThanhTien,
                        Toppings = detail.Toppings
                            .Select(topping => new OrderToppingLineViewModel
                            {
                                TenSP = topping.ToppingProduct!.TenSP,
                                GiaBan = topping.GiaBan
                            })
                            .ToList()
                    }).ToList()
                })
                .SingleOrDefaultAsync();

            return order == null ? NotFound() : View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmOrder(
            int orderId,
            int? selectedOrderId = null,
            string? status = null,
            int page = 1,
            int pageSize = 10,
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? orderBy = "date",
            string? orderDirection = "desc")
        {
            if (!int.TryParse(User.FindFirst("AccountId")?.Value, out var accountId))
                return Forbid();

            var employee = await _staffMemberResolver.EnsureForAccountAsync(accountId);
            var result = await _orderManagement.ConfirmAsync(orderId, User.Identity?.Name, employee.MaNV);
            SetOperationMessage(result, orderId, "xác nhận");
            return RedirectToIndex(selectedOrderId, status, page, pageSize, search, fromDate, toDate, orderBy, orderDirection);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdvanceOrder(
            int orderId,
            int? selectedOrderId = null,
            string? status = null,
            int page = 1,
            int pageSize = 10,
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? orderBy = "date",
            string? orderDirection = "desc")
        {
            if (!int.TryParse(User.FindFirst("AccountId")?.Value, out var accountId))
                return Forbid();

            var employee = await _staffMemberResolver.EnsureForAccountAsync(accountId);
            var result = await _orderManagement.AdvanceAsync(orderId, User.Identity?.Name, employee.MaNV);
            SetOperationMessage(result, orderId, "cập nhật trạng thái");
            return RedirectToIndex(selectedOrderId, status, page, pageSize, search, fromDate, toDate, orderBy, orderDirection);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(
            CancelOrderRequestModel request,
            int? selectedOrderId = null,
            string? status = null,
            int page = 1,
            int pageSize = 10,
            string? search = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? orderBy = "date",
            string? orderDirection = "desc")
        {
            if (string.IsNullOrWhiteSpace(request.CancelReason) || request.CancelReason.Trim().Length > 500)
            {
                TempData["Error"] = "Vui lòng nhập lý do hủy đơn (tối đa 500 ký tự).";
                return RedirectToIndex(selectedOrderId, status, page, pageSize, search, fromDate, toDate, orderBy, orderDirection);
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Thông tin yêu cầu hủy đơn không hợp lệ.";
                return RedirectToIndex(selectedOrderId, status, page, pageSize, search, fromDate, toDate, orderBy, orderDirection);
            }

            var result = await _orderManagement.CancelAsync(request.OrderId, request.CancelReason, User.Identity?.Name);
            SetOperationMessage(result, request.OrderId, "hủy");
            return RedirectToIndex(selectedOrderId, status, page, pageSize, search, fromDate, toDate, orderBy, orderDirection);
        }

        private IActionResult RedirectToIndex(
            int? selectedOrderId,
            string? status,
            int page,
            int pageSize,
            string? search,
            DateTime? fromDate,
            DateTime? toDate,
            string? orderBy,
            string? orderDirection)
        {
            pageSize = pageSize is 10 or 20 or 50 ? pageSize : 10;
            return RedirectToAction(nameof(Index), new
            {
                id = selectedOrderId,
                status,
                trang = page,
                pageSize,
                search,
                fromDate,
                toDate,
                orderBy,
                orderDirection
            });
        }

        private void SetOperationMessage(OrderOperationResult result, int orderId, string operation)
        {
            if (result == OrderOperationResult.Success)
            {
                TempData["Success"] = $"Đã {operation} đơn hàng #{orderId}.";
                TempData["UpdatedOrderId"] = orderId;
            }
            else if (result == OrderOperationResult.NotFound)
            {
                TempData["Error"] = $"Không tìm thấy đơn hàng #{orderId}.";
            }
            else if (result == OrderOperationResult.InvalidRequest)
            {
                TempData["Error"] = "Lý do hủy không hợp lệ.";
            }
            else
            {
                TempData["Error"] = $"Không thể {operation} đơn hàng #{orderId} do trạng thái hiện tại không hợp lệ.";
            }
        }
    }
}
