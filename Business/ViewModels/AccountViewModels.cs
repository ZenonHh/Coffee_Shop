using System.ComponentModel.DataAnnotations;
using CoffeeShop.Data.Entities;

namespace CoffeeShop.Business.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [DataType(DataType.Date)]
        public DateTime? NgaySinh { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = string.Empty;

        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        [DataType(DataType.Password)]
        [Display(Name = "Xác nhận mật khẩu")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class ProfileViewModel
    {
        public ProfileCustomerViewModel Customer { get; set; } = new();
        public ProfileEditViewModel EditProfile { get; set; } = new();
        public ChangePasswordViewModel ChangePassword { get; set; } = new();
        public List<ProfilePointHistoryViewModel> PointHistories { get; set; } = new();
    }

    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
        [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới")]
        [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu xác nhận không khớp")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class ProfileEditViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Số điện thoại phải gồm đúng 10 chữ số")]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(255)]
        public string? Address { get; set; }
    }

    public class ProfileCustomerViewModel
    {
        public int MaKH { get; set; }
        public string? TaiKhoan { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string Sdt { get; set; } = string.Empty;
        public string? Email { get; set; }
        public int DiemTichLuy { get; set; }
        public string HangTV { get; set; } = string.Empty;
        public string? DiaChi { get; set; }
    }

    public class ProfileOrderViewModel
    {
        public int MaHD { get; set; }
        public DateTime NgayTao { get; set; }
        public decimal TongTien { get; set; }
        public int TamTinh { get; set; }
        public int PhiGiao { get; set; }
        public decimal TienGiamGia { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public string? LyDoHuy { get; set; }
        public string HoTenNguoiNhan { get; set; } = string.Empty;
        public string SdtNguoiNhan { get; set; } = string.Empty;
        public string? DiaChiGiao { get; set; }
        public string? GhiChu { get; set; }
        public string PhuongThucThanhToan { get; set; } = "COD";
        public List<ProfileOrderStatusViewModel> StatusHistory { get; set; } = new();
        public List<ProfileOrderLineViewModel> OrderDetails { get; set; } = new();

        public string TrangThaiThanhToan =>
            TrangThai == "Hoàn thành"
                ? "Đã thanh toán"
                : PhuongThucThanhToan.Contains("Chuyển khoản", StringComparison.OrdinalIgnoreCase)
                    ? "Chờ xác nhận thanh toán"
                    : "Chưa thanh toán";

        public string TrackerText => TrangThai switch
        {
            "Đã xác nhận" => "✓ Chờ xác nhận → ● Đã xác nhận → ○ Đang giao → ○ Hoàn thành",
            "Đang giao" => "✓ Chờ xác nhận → ✓ Đã xác nhận → ● Đang giao → ○ Hoàn thành",
            "Hoàn thành" => "✓ Chờ xác nhận → ✓ Đã xác nhận → ✓ Đang giao → ✓ Hoàn thành",
            _ => "● Chờ xác nhận → ○ Đã xác nhận → ○ Đang giao → ○ Hoàn thành"
        };
    }

    public class ProfileOrderLineViewModel
    {
        public int MaSP { get; set; }
        public int MaBienThe { get; set; }
        public string TenSP { get; set; } = string.Empty;
        public string? HinhAnh { get; set; }
        public string KichCo { get; set; } = string.Empty;
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public decimal ThanhTien { get; set; }
        public List<string> Toppings { get; set; } = new();
    }

    public class ProfileOrderStatusViewModel
    {
        public string TrangThai { get; set; } = string.Empty;
        public DateTime ThoiGian { get; set; }
    }

    public class ProfilePointHistoryViewModel
    {
        public string? LyDo { get; set; }
        public DateTime NgayThucHien { get; set; }
        public int DiemThayDoi { get; set; }
    }
}
