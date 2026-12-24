using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeeShop.Data.Entities
{
    [Table("ChuongTrinhKhuyenMai")]
    public class PromotionProgram
    {
        [Key]
        public int MaCTKM { get; set; }

        [Required]
        [MaxLength(150)]
        public string TenCTKM { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? MoTa { get; set; }

        public DateTime? NgayBatDau { get; set; }

        public DateTime? NgayKetThuc { get; set; }

        /// <summary>
        /// draft | active | paused | expired
        /// </summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "active";

        /// <summary>
        /// percent | fixed | order_threshold
        /// </summary>
        [Required]
        [MaxLength(30)]
        public string DiscountType { get; set; } = "percent";

        [Column(TypeName = "decimal(12,2)")]
        public decimal DiscountValue { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal? MaxDiscountAmount { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal MinOrderAmount { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal? OrderDiscountValue { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal? OrderMinOrderAmount { get; set; }

        public bool TrangThai { get; set; } = true;

        public virtual ICollection<Voucher> Vouchers { get; set; } = new List<Voucher>();
        public virtual ICollection<PromotionProduct> PromotionProducts { get; set; } = new List<PromotionProduct>();
        public virtual ICollection<PromotionOrderDiscountTier> OrderDiscountTiers { get; set; } = new List<PromotionOrderDiscountTier>();

        public bool IsCurrentlyActive(DateTime now) =>
            string.Equals(Status, "active", StringComparison.OrdinalIgnoreCase)
            && TrangThai
            && (!NgayBatDau.HasValue || now >= NgayBatDau.Value)
            && (!NgayKetThuc.HasValue || now <= NgayKetThuc.Value);
    }

    [Table("ChuongTrinhKhuyenMaiMucHoaDon")]
    public class PromotionOrderDiscountTier
    {
        [Key]
        public int MaMucGiamHD { get; set; }

        public int MaCTKM { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal MinOrderAmount { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal DiscountAmount { get; set; }

        [ForeignKey(nameof(MaCTKM))]
        public virtual PromotionProgram? PromotionProgram { get; set; }
    }

    [Table("KhuyenMaiSanPham")]
    public class PromotionProduct
    {
        [Key]
        public int MaKMSP { get; set; }

        public int? MaCTKM { get; set; }

        public int? MaVoucher { get; set; }

        public int MaSP { get; set; }

        /// <summary>
        /// 1 = Giảm theo phần trăm (%), 2 = Giảm tiền trực tiếp (VNĐ), 3 = Đồng giá (VNĐ)
        /// </summary>
        public int LoaiGiamGia { get; set; } = 1;

        [Column(TypeName = "decimal(12,2)")]
        public decimal GiaTriGiam { get; set; }

        public bool ShowOnStorefront { get; set; } = true;

        public int SortOrder { get; set; } = 0;

        public bool TrangThai { get; set; } = true;

        [ForeignKey(nameof(MaCTKM))]
        public virtual PromotionProgram? PromotionProgram { get; set; }

        [ForeignKey(nameof(MaVoucher))]
        public virtual Voucher? Voucher { get; set; }

        [ForeignKey(nameof(MaSP))]
        public virtual Product? Product { get; set; }
    }

    [Table("Voucher")]
    public class Voucher
    {
        [Key]
        public int MaVoucher { get; set; }

        public int? MaKH { get; set; }

        [ForeignKey(nameof(MaKH))]
        public virtual Customer? Customer { get; set; }

        /// <summary>
        /// all | tier | selected
        /// </summary>
        [Required]
        [MaxLength(10)]
        public string AudienceType { get; set; } = "all";

        [MaxLength(20)]
        public string? AudienceTier { get; set; }

        public virtual ICollection<VoucherCustomer> CustomerAssignments { get; set; } = new List<VoucherCustomer>();

        public int? MaCTKM { get; set; }

        [ForeignKey(nameof(MaCTKM))]
        public virtual PromotionProgram? PromotionProgram { get; set; }

        /// <summary>
        /// 1 = Giảm theo phần trăm (%), 2 = Giảm tiền trực tiếp (VNĐ), 3 = Đồng giá / Giảm trực tiếp trên sản phẩm
        /// </summary>
        public int LoaiGiamGia { get; set; } = 1;

        [Required]
        [MaxLength(50)]
        public string MaCode { get; set; } = string.Empty;

        [MaxLength(20)]
        public string PhanLoaiGiam { get; set; } = "PERCENT";

        [Column(TypeName = "decimal(12,2)")]
        public decimal GiaTriGiam { get; set; }

        

        [MaxLength(150)]
        public string? TenChuongTrinh { get; set; }

        public DateTime? NgayBatDau { get; set; }

        public DateTime? NgayKetThuc { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal DonToiThieu { get; set; } = 0;

        [Column(TypeName = "decimal(12,2)")]
        public decimal? GiamToiDa { get; set; }

        public int SoLuongToiDa { get; set; } = 100;

        public int SoLuongDaDung { get; set; }

        /// <summary>
        /// single | multi
        /// </summary>
        [Required]
        [MaxLength(10)]
        public string UsageType { get; set; } = "multi";

        public bool IsRedeemableByPoints { get; set; }

        public int PointsCost { get; set; }

        public bool TrangThai { get; set; } = true;

        [NotMapped]
        public bool IsSingleUse => string.Equals(UsageType, "single", StringComparison.OrdinalIgnoreCase) || SoLuongToiDa == 1;

        [NotMapped]
        public string UsageTypeLabel => IsSingleUse ? "Dùng 1 lần" : "Dùng nhiều lần";

        [NotMapped]
        public int EffectiveDiscountType => LoaiGiamGia is 1 or 2 or 3
            ? LoaiGiamGia
            : (string.Equals(PhanLoaiGiam, "AMOUNT", StringComparison.OrdinalIgnoreCase) ? 2 : 1);

        [NotMapped]
        public string DiscountTypeLabel => EffectiveDiscountType switch
        {
            1 => "Giảm theo %",
            2 => "Giảm tiền (VNĐ)",
            3 => "Đồng giá / Theo món",
            _ => "Giảm theo %"
        };
    }

    [Table("VoucherCustomer")]
    public class VoucherCustomer
    {
        public int MaVoucher { get; set; }

        public int MaKH { get; set; }

        public bool IsUsed { get; set; }

        public DateTime? UsedAt { get; set; }

        [ForeignKey(nameof(MaVoucher))]
        public virtual Voucher? Voucher { get; set; }

        [ForeignKey(nameof(MaKH))]
        public virtual Customer? Customer { get; set; }
    }

    [Table("HoaDon")]
    public class Order
    {
        [Key]
        public int MaHD { get; set; }

        public int? MaKH { get; set; }

        public int? MaCTKM { get; set; }

        [MaxLength(50)]
        public string LoaiDonHang { get; set; } = "Giao hàng";

        [Column(TypeName = "decimal(12,2)")]
        public decimal TongTien { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal TienGiamGia { get; set; }

        public int? MaVoucher { get; set; }

        public int TamTinh { get; set; }

        public int PhiGiao { get; set; }

        [MaxLength(50)]
        public string TrangThai { get; set; } = "Chờ xác nhận";

        [MaxLength(500)]
        public string? LyDoHuy { get; set; }

        [MaxLength(100)]
        public string? NguoiXuLy { get; set; }

        public DateTime? NgayCapNhat { get; set; }

        public int? MaNV { get; set; }

        [MaxLength(50)]
        public string PhuongThucThanhToan { get; set; } = "COD";

        public DateTime NgayTao { get; set; } = DateTime.Now;

        [Required]
        [MaxLength(100)]
        public string HoTenNguoiNhan { get; set; } = string.Empty;

        [Required]
        [MaxLength(15)]
        public string SdtNguoiNhan { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? DiaChiGiao { get; set; }

        [MaxLength(255)]
        public string? GhiChu { get; set; }

        [ForeignKey("MaKH")]
        public virtual Customer? Customer { get; set; }

        [ForeignKey("MaVoucher")]
        public virtual Voucher? Voucher { get; set; }

        [ForeignKey("MaCTKM")]
        public virtual PromotionProgram? PromotionProgram { get; set; }

        [ForeignKey("MaNV")]
        public virtual StaffMember? StaffMember { get; set; }

        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
        public virtual ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();
    }

    [Table("LichSuTrangThaiHoaDon")]
    public class OrderStatusHistory
    {
        [Key]
        public int MaLichSu { get; set; }

        public int MaHD { get; set; }

        [Required]
        [MaxLength(50)]
        public string TrangThai { get; set; } = string.Empty;

        public DateTime ThoiGian { get; set; }

        [MaxLength(100)]
        public string? NguoiXuLy { get; set; }

        [ForeignKey(nameof(MaHD))]
        public virtual Order? Order { get; set; }
    }

    [Table("ChiTietHoaDon")]
    public class OrderDetail
    {
        [Key]
        public int MaCTHD { get; set; }

        public int MaHD { get; set; }

        public int MaSP { get; set; }

        public int MaBienThe { get; set; }

        public int SoLuong { get; set; } = 1;

        [Column(TypeName = "decimal(12,2)")]
        public decimal GiaBan { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal ThanhTien { get; set; }

        public int TienTopping { get; set; } = 0;

        // Snapshot giá lúc đặt hàng, không tính lại khi xem lịch sử đơn
        [Column(TypeName = "decimal(12,2)")]
        public decimal OriginalPrice { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal DiscountAmount { get; set; }

        [Column(TypeName = "decimal(12,2)")]
        public decimal FinalPrice { get; set; }

        public int? PromotionId { get; set; }

        public int? VoucherId { get; set; }

        [ForeignKey("MaHD")]
        public virtual Order? Order { get; set; }

        [ForeignKey("MaSP")]
        public virtual Product? Product { get; set; }

        [ForeignKey("MaBienThe")]
        public virtual ProductVariant? Variant { get; set; }

        public virtual ICollection<OrderDetailTopping> Toppings { get; set; } = new List<OrderDetailTopping>();
    }

    [Table("ChiTietHoaDon_Topping")]
    public class OrderDetailTopping
    {
        public int MaCTHD { get; set; }

        public int MaSP { get; set; }

        public int GiaBan { get; set; }

        [ForeignKey("MaCTHD")]
        public virtual OrderDetail? OrderDetail { get; set; }

        [ForeignKey("MaSP")]
        public virtual Product? ToppingProduct { get; set; }
    }
}
