-- =====================================================================
-- Coffee Shop DB - MSSQL Setup Script (All-in-One Database)
-- Tao moi CoffeeShopDb, tao schema hien tai va nap du lieu demo.
-- CANH BAO: xoa toan bo bang va du lieu cu trong CoffeeShopDb neu database da ton tai.
-- Chay tren LocalDB, SQL Server hoac SQLEXPRESS; can SQL Server Management Studio/sqlcmd.
-- =====================================================================
USE [master];
GO

IF DB_ID(N'CoffeeShopDb') IS NULL
BEGIN
    CREATE DATABASE [CoffeeShopDb];
END;
GO

USE [CoffeeShopDb];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Xoa khoa ngoai cu va xoa toan bo bang cu truoc khi tao lai database demo.
DECLARE @sql NVARCHAR(MAX) = N'';
SELECT @sql += N'ALTER TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';' + CHAR(13)
FROM sys.foreign_keys fk
INNER JOIN sys.tables t ON fk.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id;
IF LEN(@sql) > 0 EXEC sp_executesql @sql;

SET @sql = N'';
SELECT @sql += N'DROP TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N';' + CHAR(13)
FROM sys.tables t
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id;
IF LEN(@sql) > 0 EXEC sp_executesql @sql;
GO

/****** Object:  Table [dbo].[bienthesanpham]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[bienthesanpham](
	[MaBienThe] [int] IDENTITY(1,1) NOT NULL,
	[MaSP] [int] NOT NULL,
	[KichCo] [nvarchar](10) NOT NULL,
	[GiaBan] [decimal](12, 2) NOT NULL,
	[TrangThai] [bit] NULL,
 CONSTRAINT [PK_bienthesanpham] PRIMARY KEY CLUSTERED 
(
	[MaBienThe] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[calam]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[calam](
	[MaCaLam] [int] IDENTITY(1,1) NOT NULL,
	[MaNV] [int] NOT NULL,
	[GioMoCa] [datetime2](7) NULL,
	[GioDongCa] [datetime2](7) NULL,
	[TienDauCa] [decimal](12, 2) NULL,
	[TienCuoiCa] [decimal](12, 2) NULL,
 CONSTRAINT [PK_calam] PRIMARY KEY CLUSTERED 
(
	[MaCaLam] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[cauhoikhaosat]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[cauhoikhaosat](
	[MaCauHoi] [int] IDENTITY(1,1) NOT NULL,
	[MaKhaoSat] [int] NOT NULL,
	[NoiDungCauHoi] [nvarchar](255) NOT NULL,
	[LoaiCauHoi] [nvarchar](50) NULL,
 CONSTRAINT [PK_cauhoikhaosat] PRIMARY KEY CLUSTERED 
(
	[MaCauHoi] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[cautraloi]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[cautraloi](
	[MaCauTraLoi] [int] IDENTITY(1,1) NOT NULL,
	[MaLoiMoi] [int] NULL,
	[MaCauHoi] [int] NOT NULL,
	[MaDanhMuc] [int] NULL,
	[NoiDungTraLoi] [nvarchar](max) NULL,
	[NgayTraLoi] [datetime2](7) NULL,
 CONSTRAINT [PK_cautraloi] PRIMARY KEY CLUSTERED 
(
	[MaCauTraLoi] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[chitietgiohang]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[chitietgiohang](
	[MaCTGH] [int] IDENTITY(1,1) NOT NULL,
	[MaGioHang] [int] NOT NULL,
	[MaBienThe] [int] NOT NULL,
	[MaSP] [int] NOT NULL,
	[SoLuong] [int] NULL,
	[KhoaDong] [nvarchar](100) NOT NULL,
 CONSTRAINT [PK_chitietgiohang] PRIMARY KEY CLUSTERED 
(
	[MaCTGH] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[chitietgiohang_topping]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[chitietgiohang_topping](
	[MaCTGH] [int] NOT NULL,
	[MaSP] [int] NOT NULL,
 CONSTRAINT [PK_chitietgiohang_topping] PRIMARY KEY CLUSTERED 
(
	[MaCTGH] ASC,
	[MaSP] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[chitiethoadon]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[chitiethoadon](
	[MaCTHD] [int] IDENTITY(1,1) NOT NULL,
	[MaHD] [int] NOT NULL,
	[MaSP] [int] NOT NULL,
	[MaBienThe] [int] NOT NULL,
	[SoLuong] [int] NOT NULL,
	[GiaBan] [decimal](12, 2) NOT NULL,
	[ThanhTien] [decimal](12, 2) NOT NULL,
	[TienTopping] [int] NOT NULL,
 CONSTRAINT [PK_chitiethoadon] PRIMARY KEY CLUSTERED 
(
	[MaCTHD] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[chitiethoadon_topping]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[chitiethoadon_topping](
	[MaCTHD] [int] NOT NULL,
	[MaSP] [int] NOT NULL,
	[GiaBan] [int] NOT NULL,
 CONSTRAINT [PK_chitiethoadon_topping] PRIMARY KEY CLUSTERED 
(
	[MaCTHD] ASC,
	[MaSP] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[chitietkm]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[chitietkm](
	[MaCTKM] [int] IDENTITY(1,1) NOT NULL,
	[TenCTKM] [nvarchar](150) NOT NULL,
	[NgayBatDau] [datetime2](7) NOT NULL,
	[NgayKetThuc] [datetime2](7) NOT NULL,
	[MoTa] [nvarchar](255) NULL,
	[TrangThai] [bit] NULL,
 CONSTRAINT [PK_chitietkm] PRIMARY KEY CLUSTERED 
(
	[MaCTKM] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[chitietphieunhap]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[chitietphieunhap](
	[MaCTPN] [int] IDENTITY(1,1) NOT NULL,
	[MaPN] [int] NOT NULL,
	[MaNL] [int] NULL,
	[SoLuong] [decimal](10, 2) NOT NULL,
	[DonGia] [decimal](12, 2) NOT NULL,
	[ThanhTien] [decimal](12, 2) NOT NULL,
	[MaSP] [int] NULL,
 CONSTRAINT [PK_chitietphieunhap] PRIMARY KEY CLUSTERED 
(
	[MaCTPN] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[CoffeeShopBrowserCart]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CoffeeShopBrowserCart](
	[Id] [uniqueidentifier] NOT NULL,
	[CartJson] [nvarchar](max) NOT NULL,
	[UpdatedAtUtc] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_CoffeeShopBrowserCart] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ctkm_theo_hoadon]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ctkm_theo_hoadon](
	[MaKMDon] [int] IDENTITY(1,1) NOT NULL,
	[MaCTKM] [int] NOT NULL,
	[DonToiThieu] [decimal](12, 2) NOT NULL,
	[KieuGiam] [nvarchar](10) NULL,
	[GiaTriGiam] [decimal](12, 2) NOT NULL,
	[GiamToiDa] [decimal](12, 2) NULL,
 CONSTRAINT [PK_ctkm_theo_hoadon] PRIMARY KEY CLUSTERED 
(
	[MaKMDon] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[ctkm_theo_sp]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[ctkm_theo_sp](
	[MaKMSP] [int] IDENTITY(1,1) NOT NULL,
	[MaCTKM] [int] NOT NULL,
	[MaSP] [int] NOT NULL,
	[KieuGiam] [nvarchar](10) NULL,
	[GiaTriGiam] [decimal](12, 2) NOT NULL,
 CONSTRAINT [PK_ctkm_theo_sp] PRIMARY KEY CLUSTERED 
(
	[MaKMSP] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[danhmucluachon]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[danhmucluachon](
	[MaDanhMuc] [int] IDENTITY(1,1) NOT NULL,
	[MaCauHoi] [int] NOT NULL,
	[NoiDungLuaChon] [nvarchar](255) NOT NULL,
	[ThuTuHienThi] [int] NULL,
 CONSTRAINT [PK_danhmucluachon] PRIMARY KEY CLUSTERED 
(
	[MaDanhMuc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[giohang]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[giohang](
	[MaGioHang] [int] IDENTITY(1,1) NOT NULL,
	[MaKH] [int] NOT NULL,
	[NgayTao] [datetime2](7) NULL,
 CONSTRAINT [PK_giohang] PRIMARY KEY CLUSTERED 
(
	[MaGioHang] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[hoadon]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[hoadon](
	[MaHD] [int] IDENTITY(1,1) NOT NULL,
	[MaCaLam] [int] NULL,
	[MaKH] [int] NULL,
	[MaNV] [int] NULL,
	[MaCTKM] [int] NULL,
	[LoaiDonHang] [nvarchar](50) NULL,
	[TongTien] [decimal](12, 2) NULL,
	[TienGiamGia] [decimal](12, 2) NULL,
	[TrangThai] [nvarchar](50) NOT NULL,
	[NgayTao] [datetime2](7) NULL,
	[PhiGiao] [int] NOT NULL,
	[HoTenNguoiNhan] [nvarchar](100) NOT NULL,
	[SdtNguoiNhan] [nvarchar](15) NOT NULL,
	[DiaChiGiao] [nvarchar](255) NULL,
	[GhiChu] [nvarchar](255) NULL,
	[TamTinh] [int] NOT NULL,
	[MaVoucher] [int] NULL,
	[LyDoHuy] [nvarchar](500) NULL,
	[NguoiXuLy] [nvarchar](100) NULL,
	[NgayCapNhat] [datetime2](7) NULL,
	[PhuongThucThanhToan] [nvarchar](50) NOT NULL,
 CONSTRAINT [PK_hoadon] PRIMARY KEY CLUSTERED 
(
	[MaHD] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[khachhang]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[khachhang](
	[MaKH] [int] IDENTITY(1,1) NOT NULL,
	[TaiKhoan] [nvarchar](50) NULL,
	[MatKhau] [nvarchar](255) NULL,
	[HoTen] [nvarchar](100) NOT NULL,
	[Sdt] [nvarchar](20) NOT NULL,
	[Email] [nvarchar](100) NULL,
	[DiemTichLuy] [int] NULL,
	[HangTV] [nvarchar](20) NULL,
	[NgayTao] [datetime2](7) NULL,
	[DiaChi] [nvarchar](255) NULL,
	[TrangThai] [bit] NOT NULL,
	[NgaySinh] [date] NULL,
 CONSTRAINT [PK_khachhang] PRIMARY KEY CLUSTERED 
(
	[MaKH] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[khaosat]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[khaosat](
	[MaKhaoSat] [int] IDENTITY(1,1) NOT NULL,
	[MaTaiKhoan] [int] NOT NULL,
	[TieuDe] [nvarchar](255) NOT NULL,
	[MoTa] [nvarchar](max) NULL,
	[NgayBatDau] [datetime2](7) NOT NULL,
	[NgayKetThuc] [datetime2](7) NOT NULL,
	[DoiTuong] [nvarchar](20) NOT NULL CONSTRAINT [DF_khaosat_DoiTuong] DEFAULT (N'TatCa'),
 CONSTRAINT [PK_khaosat] PRIMARY KEY CLUSTERED 
(
	[MaKhaoSat] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[lichsudiem]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[lichsudiem](
	[MaLSD] [int] IDENTITY(1,1) NOT NULL,
	[MaHD] [int] NULL,
	[MaKH] [int] NOT NULL,
	[DiemThayDoi] [int] NOT NULL,
	[LyDo] [nvarchar](255) NULL,
	[NgayThucHien] [datetime2](7) NULL,
 CONSTRAINT [PK_lichsudiem] PRIMARY KEY CLUSTERED 
(
	[MaLSD] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[LienHe]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[LienHe](
	[MaLienHe] [int] IDENTITY(1,1) NOT NULL,
	[HoTen] [nvarchar](100) NOT NULL,
	[Email] [nvarchar](150) NOT NULL,
	[ChuDe] [nvarchar](255) NULL,
	[NoiDung] [nvarchar](max) NOT NULL,
	[NgayGui] [datetime2](7) NOT NULL,
	[TrangThai] [nvarchar](50) NOT NULL,
	[GhiChu] [nvarchar](500) NULL,
 CONSTRAINT [PK_LienHe] PRIMARY KEY CLUSTERED 
(
	[MaLienHe] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[loaisanpham]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[loaisanpham](
	[MaLoaiSP] [int] IDENTITY(1,1) NOT NULL,
	[TenLoaiSP] [nvarchar](100) NOT NULL,
	[ThuTuHienThi] [int] NULL,
 CONSTRAINT [PK_loaisanpham] PRIMARY KEY CLUSTERED 
(
	[MaLoaiSP] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[loimoikhaosat]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[loimoikhaosat](
	[MaLoiMoi] [int] IDENTITY(1,1) NOT NULL,
	[MaKhaoSat] [int] NOT NULL,
	[MaKH] [int] NOT NULL,
	[ThoiGianGui] [datetime2](7) NULL,
	[TrangThai] [nvarchar](50) NULL,
 CONSTRAINT [PK_loimoikhaosat] PRIMARY KEY CLUSTERED 
(
	[MaLoiMoi] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[nguyenlieu]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[nguyenlieu](
	[MaNL] [int] IDENTITY(1,1) NOT NULL,
	[TenNL] [nvarchar](100) NOT NULL,
	[DonViTinh] [nvarchar](20) NULL,
	[GiaVon] [decimal](12, 2) NULL,
 CONSTRAINT [PK_nguyenlieu] PRIMARY KEY CLUSTERED 
(
	[MaNL] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[nhacungcap]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[nhacungcap](
	[MaNCC] [int] IDENTITY(1,1) NOT NULL,
	[TenNCC] [nvarchar](150) NOT NULL,
	[Sdt] [nvarchar](20) NULL,
	[DiaChi] [nvarchar](255) NULL,
	[TrangThai] [bit] NULL,
 CONSTRAINT [PK_nhacungcap] PRIMARY KEY CLUSTERED 
(
	[MaNCC] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[nhanvien]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[nhanvien](
	[MaNV] [int] IDENTITY(1,1) NOT NULL,
	[HoVaDem] [nvarchar](50) NOT NULL,
	[Ten] [nvarchar](20) NOT NULL,
	[Sdt] [nvarchar](20) NULL,
	[ChucVu] [nvarchar](50) NULL,
 CONSTRAINT [PK_nhanvien] PRIMARY KEY CLUSTERED 
(
	[MaNV] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[nhatkyhoatdong]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[nhatkyhoatdong](
	[MaNhatKy] [int] IDENTITY(1,1) NOT NULL,
	[MaTaiKhoan] [int] NOT NULL,
	[HanhDong] [nvarchar](255) NOT NULL,
	[ThoiGian] [datetime2](7) NULL,
 CONSTRAINT [PK_nhatkyhoatdong] PRIMARY KEY CLUSTERED 
(
	[MaNhatKy] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[phanhoi]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[phanhoi](
	[MaPhanHoi] [int] IDENTITY(1,1) NOT NULL,
	[MaKH] [int] NOT NULL,
	[MaSP] [int] NULL,
	[NoiDung] [nvarchar](max) NOT NULL,
	[DanhGia] [int] NULL,
	[NgayGui] [datetime2](7) NULL,
	[TrangThaiXL] [nvarchar](50) NULL,
 CONSTRAINT [PK_phanhoi] PRIMARY KEY CLUSTERED 
(
	[MaPhanHoi] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  Table [dbo].[phieunhap]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[phieunhap](
	[MaPN] [int] IDENTITY(1,1) NOT NULL,
	[MaNCC] [int] NOT NULL,
	[MaNV] [int] NOT NULL,
	[NgayNhap] [datetime2](7) NULL,
	[TongTien] [decimal](12, 2) NULL,
	[GhiChu] [nvarchar](255) NULL,
	[TrangThai] [nvarchar](50) NOT NULL,
	[NguoiLap] [nvarchar](100) NOT NULL,
	[NguoiDuyetId] [int] NULL,
	[NguoiDuyet] [nvarchar](100) NULL,
	[NgayDuyet] [datetime2](7) NULL,
 CONSTRAINT [PK_phieunhap] PRIMARY KEY CLUSTERED 
(
	[MaPN] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[sanpham]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[sanpham](
	[MaSP] [int] IDENTITY(1,1) NOT NULL,
	[MaLoaiSP] [int] NOT NULL,
	[TenSP] [nvarchar](100) NOT NULL,
	[TrangThai] [bit] NULL,
	[HinhAnh] [nvarchar](255) NULL,
	[SoLuongTon] [int] NOT NULL,
 CONSTRAINT [PK_sanpham] PRIMARY KEY CLUSTERED 
(
	[MaSP] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[taikhoan]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[taikhoan](
	[MaTaiKhoan] [int] IDENTITY(1,1) NOT NULL,
	[MaVaiTro] [int] NOT NULL,
	[TenDangNhap] [nvarchar](50) NOT NULL,
	[MatKhau] [nvarchar](255) NOT NULL,
	[HoTen] [nvarchar](100) NOT NULL,
	[TrangThai] [bit] NULL,
 CONSTRAINT [PK_taikhoan] PRIMARY KEY CLUSTERED 
(
	[MaTaiKhoan] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[thanhtoan]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[thanhtoan](
	[MaThanhToan] [int] IDENTITY(1,1) NOT NULL,
	[MaHD] [int] NOT NULL,
	[PhuongThuc] [nvarchar](50) NULL,
	[SoTien] [decimal](12, 2) NOT NULL,
	[MaGiaoDich] [nvarchar](100) NULL,
	[ThoiGian] [datetime2](7) NULL,
	[TrangThai] [tinyint] NOT NULL,
 CONSTRAINT [PK_thanhtoan] PRIMARY KEY CLUSTERED 
(
	[MaThanhToan] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[vaitro]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[vaitro](
	[MaVaiTro] [int] IDENTITY(1,1) NOT NULL,
	[TenVaiTro] [nvarchar](50) NOT NULL,
	[MoTa] [nvarchar](255) NULL,
 CONSTRAINT [PK_vaitro] PRIMARY KEY CLUSTERED 
(
	[MaVaiTro] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[voucher]    Script Date: 28/10/2026 2:36:00 CH ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[voucher](
	[MaVoucher] [int] IDENTITY(1,1) NOT NULL,
	[MaKH] [int] NULL,
	[MaCode] [nvarchar](50) NOT NULL,
	[PhanLoaiGiam] [nvarchar](20) NULL,
	[GiaTriGiam] [decimal](12, 2) NOT NULL,
	[TrangThai] [bit] NULL,
	[DonToiThieu] [decimal](12, 2) NOT NULL,
	[TenChuongTrinh] [nvarchar](150) NULL,
	[GiamToiDa] [decimal](12, 2) NULL,
	[SoLuongToiDa] [int] NOT NULL,
	[SoLuongDaDung] [int] NOT NULL,
	[NgayBatDau] [datetime2](7) NULL,
	[NgayKetThuc] [datetime2](7) NULL,
 CONSTRAINT [PK_voucher] PRIMARY KEY CLUSTERED 
(
	[MaVoucher] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
SET IDENTITY_INSERT [dbo].[bienthesanpham] ON 

INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (1, 1, N'M', CAST(29000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (2, 1, N'L', CAST(35000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (3, 2, N'M', CAST(32000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (4, 2, N'L', CAST(39000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (5, 3, N'M', CAST(32000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (6, 3, N'L', CAST(39000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (7, 4, N'M', CAST(39000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (8, 4, N'L', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (9, 5, N'M', CAST(35000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (10, 5, N'L', CAST(42000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (11, 6, N'M', CAST(32000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (12, 6, N'L', CAST(39000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (13, 7, N'M', CAST(35000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (14, 7, N'L', CAST(42000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (15, 8, N'M', CAST(38000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (16, 8, N'L', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (17, 9, N'M', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (18, 9, N'L', CAST(52000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (19, 10, N'M', CAST(49000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (20, 10, N'L', CAST(56000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (21, 11, N'M', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (22, 11, N'L', CAST(52000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (23, 12, N'M', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (24, 12, N'L', CAST(52000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (25, 13, N'M', CAST(49000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (26, 13, N'L', CAST(56000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (27, 14, N'M', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (28, 14, N'L', CAST(55000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (29, 15, N'M', CAST(49000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (30, 15, N'L', CAST(59000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (31, 16, N'M', CAST(49000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (32, 16, N'L', CAST(59000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (33, 17, N'M', CAST(52000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (34, 17, N'L', CAST(62000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (35, 18, N'M', CAST(39000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (36, 18, N'L', CAST(49000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (37, 19, N'M', CAST(39000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (38, 19, N'L', CAST(49000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (39, 20, N'M', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (40, 20, N'L', CAST(55000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (41, 21, N'M', CAST(42000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (42, 21, N'L', CAST(52000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (43, 22, N'M', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (44, 22, N'L', CAST(55000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (45, 23, N'M', CAST(39000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (46, 23, N'L', CAST(49000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (47, 24, N'M', CAST(39000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (48, 24, N'L', CAST(49000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (49, 25, N'M', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (50, 25, N'L', CAST(55000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (51, 26, N'M', CAST(42000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (52, 26, N'L', CAST(52000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (53, 27, N'M', CAST(42000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (54, 27, N'L', CAST(52000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (55, 28, N'M', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (56, 28, N'L', CAST(55000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (57, 29, N'Mặc định', CAST(25000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (58, 30, N'Mặc định', CAST(22000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (59, 31, N'Mặc định', CAST(25000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (60, 32, N'Mặc định', CAST(35000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (61, 33, N'Mặc định', CAST(38000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (62, 34, N'Mặc định', CAST(29000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (63, 35, N'Mặc định', CAST(25000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (64, 36, N'Mặc định', CAST(39000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (65, 37, N'Mặc định', CAST(42000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (66, 38, N'Mặc định', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (67, 39, N'Mặc định', CAST(10000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (68, 40, N'Mặc định', CAST(12000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (69, 41, N'Mặc định', CAST(12000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (70, 42, N'Mặc định', CAST(10000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (71, 43, N'Mặc định', CAST(12000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (72, 44, N'Mặc định', CAST(10000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (73, 45, N'Mặc định', CAST(10000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (74, 46, N'Mặc định', CAST(10000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (75, 47, N'M', CAST(47000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (76, 47, N'L', CAST(69000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (77, 48, N'M', CAST(45000.00 AS Decimal(12, 2)), 1)
INSERT [dbo].[bienthesanpham] ([MaBienThe], [MaSP], [KichCo], [GiaBan], [TrangThai]) VALUES (78, 1, N'L', CAST(65000.00 AS Decimal(12, 2)), 1)
SET IDENTITY_INSERT [dbo].[bienthesanpham] OFF
GO
SET IDENTITY_INSERT [dbo].[chitietgiohang] ON 

INSERT [dbo].[chitietgiohang] ([MaCTGH], [MaGioHang], [MaBienThe], [MaSP], [SoLuong], [KhoaDong]) VALUES (3, 5, 13, 7, 1, N'13:42')
SET IDENTITY_INSERT [dbo].[chitietgiohang] OFF
GO
INSERT [dbo].[chitietgiohang_topping] ([MaCTGH], [MaSP]) VALUES (3, 42)
GO
SET IDENTITY_INSERT [dbo].[chitiethoadon] ON 

INSERT [dbo].[chitiethoadon] ([MaCTHD], [MaHD], [MaSP], [MaBienThe], [SoLuong], [GiaBan], [ThanhTien], [TienTopping]) VALUES (1, 2, 7, 13, 3, CAST(35000.00 AS Decimal(12, 2)), CAST(105000.00 AS Decimal(12, 2)), 0)
SET IDENTITY_INSERT [dbo].[chitiethoadon] OFF
GO
SET IDENTITY_INSERT [dbo].[giohang] ON 

INSERT [dbo].[giohang] ([MaGioHang], [MaKH], [NgayTao]) VALUES (5, 1, CAST(N'2026-10-10T22:27:01.0000000' AS DateTime2))
SET IDENTITY_INSERT [dbo].[giohang] OFF
GO
SET IDENTITY_INSERT [dbo].[hoadon] ON 

INSERT [dbo].[hoadon] ([MaHD], [MaCaLam], [MaKH], [MaNV], [MaCTKM], [LoaiDonHang], [TongTien], [TienGiamGia], [TrangThai], [NgayTao], [PhiGiao], [HoTenNguoiNhan], [SdtNguoiNhan], [DiaChiGiao], [GhiChu], [TamTinh], [MaVoucher], [LyDoHuy], [NguoiXuLy], [NgayCapNhat], [PhuongThucThanhToan]) VALUES (2, NULL, 1, 1, NULL, N'1', CAST(105000.00 AS Decimal(12, 2)), CAST(0.00 AS Decimal(12, 2)), N'Hoàn tất', CAST(N'2026-10-12T09:26:09.0000000' AS DateTime2), 0, N'nguyen van a', N'0909090909', N'120 yen lang thanh pho ha noi', NULL, 105000, NULL, NULL, NULL, NULL, N'COD')
SET IDENTITY_INSERT [dbo].[hoadon] OFF
GO
SET IDENTITY_INSERT [dbo].[khachhang] ON 

INSERT [dbo].[khachhang] ([MaKH], [TaiKhoan], [MatKhau], [HoTen], [Sdt], [Email], [DiemTichLuy], [HangTV], [NgayTao], [DiaChi], [TrangThai], [NgaySinh]) VALUES (1, N'user01', N'$2y$10$x0gqtT./APiYudtODvg/IewGSv2PxjNDxDWQVq8GuMcz7mGeL8Yxy', N'nguyen van a', N'0909090909', NULL, 0, N'Đồng', CAST(N'2026-10-06T14:44:33.0000000' AS DateTime2), NULL, 1, NULL)
INSERT [dbo].[khachhang] ([MaKH], [TaiKhoan], [MatKhau], [HoTen], [Sdt], [Email], [DiemTichLuy], [HangTV], [NgayTao], [DiaChi], [TrangThai], [NgaySinh]) VALUES (2, N'user02', N'$2y$10$EntbLUusT30vc/LeUP.3RegMY4E8djOnX6ojiS9ehBwkGDMxiD88.', N'Nguyen van b', N'0909090909222', N'user02@gmail.com', 0, N'Đồng', CAST(N'2026-10-13T13:35:17.0000000' AS DateTime2), NULL, 1, NULL)
SET IDENTITY_INSERT [dbo].[khachhang] OFF
GO
SET IDENTITY_INSERT [dbo].[loaisanpham] ON 

INSERT [dbo].[loaisanpham] ([MaLoaiSP], [TenLoaiSP], [ThuTuHienThi]) VALUES (1, N'Cà Phê Espresso', 10)
INSERT [dbo].[loaisanpham] ([MaLoaiSP], [TenLoaiSP], [ThuTuHienThi]) VALUES (2, N'Cà Phê Phin Mê', 20)
INSERT [dbo].[loaisanpham] ([MaLoaiSP], [TenLoaiSP], [ThuTuHienThi]) VALUES (3, N'Cold Brew', 30)
INSERT [dbo].[loaisanpham] ([MaLoaiSP], [TenLoaiSP], [ThuTuHienThi]) VALUES (4, N'Matcha', 40)
INSERT [dbo].[loaisanpham] ([MaLoaiSP], [TenLoaiSP], [ThuTuHienThi]) VALUES (5, N'Trà Sữa', 50)
INSERT [dbo].[loaisanpham] ([MaLoaiSP], [TenLoaiSP], [ThuTuHienThi]) VALUES (6, N'Trà Trái Cây', 60)
INSERT [dbo].[loaisanpham] ([MaLoaiSP], [TenLoaiSP], [ThuTuHienThi]) VALUES (7, N'Fruit Boost', 70)
INSERT [dbo].[loaisanpham] ([MaLoaiSP], [TenLoaiSP], [ThuTuHienThi]) VALUES (8, N'Bánh Ngọt', 80)
INSERT [dbo].[loaisanpham] ([MaLoaiSP], [TenLoaiSP], [ThuTuHienThi]) VALUES (9, N'Topping', 90)
SET IDENTITY_INSERT [dbo].[loaisanpham] OFF
GO
SET IDENTITY_INSERT [dbo].[nhacungcap] ON 

INSERT [dbo].[nhacungcap] ([MaNCC], [TenNCC], [Sdt], [DiaChi], [TrangThai]) VALUES (1, N'Công ty TNHH Cà phê Việt', N'02838123456', N'123 Lê Lợi, Q.1, TP.HCM', 1)
SET IDENTITY_INSERT [dbo].[nhacungcap] OFF
GO
SET IDENTITY_INSERT [dbo].[nhanvien] ON 

INSERT [dbo].[nhanvien] ([MaNV], [HoVaDem], [Ten], [Sdt], [ChucVu]) VALUES (1, N'Nguyễn', N'Văn Quản Lý', N'0901234567', N'Quản lý')
SET IDENTITY_INSERT [dbo].[nhanvien] OFF
GO
SET IDENTITY_INSERT [dbo].[sanpham] ON 

INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (1, 2, N'Phin Mê Đen', 1, N'me-den.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (2, 2, N'Phin Mê Sữa', 1, N'me-sua.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (3, 2, N'Phin Mê Xỉu', 1, N'me-xiu.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (4, 2, N'Phin Mê Dừa Non', 1, N'me-dua-non.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (5, 1, N'Americano', 1, N'americano.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (6, 1, N'Espresso Đen Đá', 1, N'espresso-den-da.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (7, 1, N'Espresso Sữa Đá', 1, N'espresso-sua-da.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (8, 1, N'Espresso Bạc Xỉu', 1, N'espresso-bac-xiu.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (9, 1, N'Latte Nguyên Bản', 1, N'latte-nguyen-ban.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (10, 1, N'Cà Phê Kem Mây Chanh Vàng', 1, N'cafe-kem-may-chanh-vang.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (11, 3, N'Cold Brew Chanh', 1, N'cold-brew-chanh.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (12, 3, N'Cold Brew Quýt', 1, N'cold-brew-quyt.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (13, 3, N'Cold Brew Tằm', 1, N'cold-brew-tam.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (14, 4, N'Matcha Latte', 1, N'matcha-latte.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (15, 4, N'Matcha Dừa Xiêm', 1, N'matcha-dua-xiem.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (16, 4, N'Matcha Bắp Bắp', 1, N'matcha-bap-bi.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (17, 4, N'Matcha Tofu', 1, N'matcha-tofu.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (18, 5, N'Trà Sữa Oolong Nướng', 1, N'tra-sua-oolong-nuong.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (19, 5, N'Trà Sữa Oolong Ba Lá', 1, N'tra-sua-oolong-ba-la.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (20, 5, N'Trà Sữa Chôm Chôm', 1, N'tra-sua-chom-chom.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (21, 5, N'Trà Sữa Thanh Hương', 1, N'tra-sua-thanh-huong.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (22, 5, N'Nhài Sữa Dẻ Cười', 1, N'nhai-sua-de-cuoi.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (23, 6, N'Trà Đào Hồng Đài', 1, N'tra-dao-hong-dai.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (24, 6, N'Trà Quýt', 1, N'tra-quyt.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (25, 6, N'Cóc Cóc Đác Đác', 1, N'coc-coc-dac-dac.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (26, 6, N'Lệ Chi Thanh Trà', 1, N'le-chi-thanh-tra.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (27, 7, N'Socola', 1, N'so-co-la.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (28, 7, N'Sữa Chua Tằm', 1, N'sua-chua-tam.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (29, 8, N'Bánh Chuối', 1, N'banh-chuoi.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (30, 8, N'Bánh Tráng Muối Tỏi', 1, N'banh-trang-muoi-toi.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (31, 8, N'Bánh Tráng Tôm Hành', 1, N'banh-trang-tom-hanh.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (32, 8, N'Bông Lan Trứng Muối', 1, N'bong-lan-trung-muoi.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (33, 8, N'Bông Lan Trứng Muối Dầu Trứng', 1, N'bong-lan-trung-muoi-dau-trung.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (34, 8, N'Crème Flan', 1, N'creme-plan.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (35, 8, N'Bánh Flan', 1, N'plan.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (36, 8, N'Bánh Phô Mai Chanh Dây', 1, N'pho-mai-chanh-day.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (37, 8, N'Bánh Phô Mai Tan Chảy', 1, N'pho-mai-tan-chay.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (38, 8, N'Bánh Phô Mai Tom & Jerry', 1, N'tom-and-jerry.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (39, 9, N'Huyền Châu', 1, N'huyen-chau.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (40, 9, N'Phô Mai Dẻo', 1, N'pho-mai-deo.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (41, 9, N'Tofu', 1, N'tofu.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (42, 9, N'Thạch Hồng Đài', 1, N'thach-hong-dai.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (43, 9, N'Thốt Nốt', 1, N'thot-not.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (44, 9, N'Trân Châu Dừa', 1, N'tran-chau-dua.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (45, 9, N'Trân Châu Matcha', 1, N'tran-chau-matcha.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (46, 9, N'Trân Châu Trắng', 1, N'tranchau-trang.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (47, 7, N'Bơ Già Dừa Non', 1, N'bo-dua-non.png', 50)
INSERT [dbo].[sanpham] ([MaSP], [MaLoaiSP], [TenSP], [TrangThai], [HinhAnh], [SoLuongTon]) VALUES (48, 7, N' Bơ Sáp Khoai Môn Macchiato', 1, N'bo-khoaimon.png', 50)
SET IDENTITY_INSERT [dbo].[sanpham] OFF
GO
SET IDENTITY_INSERT [dbo].[taikhoan] ON 

INSERT [dbo].[taikhoan] ([MaTaiKhoan], [MaVaiTro], [TenDangNhap], [MatKhau], [HoTen], [TrangThai]) VALUES (4, 4, N'admin', N'$2y$10$k23UXslDcs947rkCallV5OIgKO6A2HZCBtD9WUev7buorq8oVtz1i', N'Quản trị viên', 1)
SET IDENTITY_INSERT [dbo].[taikhoan] OFF
GO
SET IDENTITY_INSERT [dbo].[thanhtoan] ON 

INSERT [dbo].[thanhtoan] ([MaThanhToan], [MaHD], [PhuongThuc], [SoTien], [MaGiaoDich], [ThoiGian], [TrangThai]) VALUES (1, 2, N'COD', CAST(105000.00 AS Decimal(12, 2)), NULL, CAST(N'2026-10-12T09:26:09.0000000' AS DateTime2), 0)
SET IDENTITY_INSERT [dbo].[thanhtoan] OFF
GO
SET IDENTITY_INSERT [dbo].[vaitro] ON 

INSERT [dbo].[vaitro] ([MaVaiTro], [TenVaiTro], [MoTa]) VALUES (3, N'NhanVien', N'Nhân viên vận hành')
INSERT [dbo].[vaitro] ([MaVaiTro], [TenVaiTro], [MoTa]) VALUES (4, N'Admin', N'Quản trị hệ thống')
SET IDENTITY_INSERT [dbo].[vaitro] OFF
GO
IF NOT EXISTS (SELECT 1 FROM [dbo].[vaitro] WHERE [TenVaiTro] = N'CRM')
    INSERT [dbo].[vaitro] ([TenVaiTro], [MoTa]) VALUES (N'CRM', N'Nhân viên chăm sóc khách hàng và CRM')
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_chitietgiohang_uq_dong]    Script Date: 28/10/2026 2:36:00 CH ******/
ALTER TABLE [dbo].[chitietgiohang] ADD  CONSTRAINT [UQ_chitietgiohang_uq_dong] UNIQUE NONCLUSTERED 
(
	[MaGioHang] ASC,
	[KhoaDong] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_khachhang_Sdt]    Script Date: 28/10/2026 2:36:00 CH ******/
ALTER TABLE [dbo].[khachhang] ADD  CONSTRAINT [UQ_khachhang_Sdt] UNIQUE NONCLUSTERED 
(
	[Sdt] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_khachhang_Email]    Script Date: 28/10/2026 2:36:00 CH ******/
CREATE UNIQUE NONCLUSTERED INDEX [UQ_khachhang_Email] ON [dbo].[khachhang]
(
	[Email] ASC
)
WHERE ([Email] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_khachhang_TaiKhoan]    Script Date: 28/10/2026 2:36:00 CH ******/
CREATE UNIQUE NONCLUSTERED INDEX [UQ_khachhang_TaiKhoan] ON [dbo].[khachhang]
(
	[TaiKhoan] ASC
)
WHERE ([TaiKhoan] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_taikhoan_TenDangNhap]    Script Date: 28/10/2026 2:36:00 CH ******/
ALTER TABLE [dbo].[taikhoan] ADD  CONSTRAINT [UQ_taikhoan_TenDangNhap] UNIQUE NONCLUSTERED 
(
	[TenDangNhap] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_voucher_MaCode]    Script Date: 28/10/2026 2:36:00 CH ******/
ALTER TABLE [dbo].[voucher] ADD  CONSTRAINT [UQ_voucher_MaCode] UNIQUE NONCLUSTERED 
(
	[MaCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[bienthesanpham] ADD  DEFAULT ((1)) FOR [TrangThai]
GO
ALTER TABLE [dbo].[calam] ADD  DEFAULT (getdate()) FOR [GioMoCa]
GO
ALTER TABLE [dbo].[calam] ADD  DEFAULT ((0.00)) FOR [TienDauCa]
GO
ALTER TABLE [dbo].[cauhoikhaosat] ADD  DEFAULT (N'TRAC_NGHIEM') FOR [LoaiCauHoi]
GO
ALTER TABLE [dbo].[cautraloi] ADD  DEFAULT (getdate()) FOR [NgayTraLoi]
GO
ALTER TABLE [dbo].[chitietgiohang] ADD  DEFAULT ((1)) FOR [SoLuong]
GO
ALTER TABLE [dbo].[chitiethoadon] ADD  DEFAULT ((0)) FOR [TienTopping]
GO
ALTER TABLE [dbo].[chitietkm] ADD  DEFAULT ((1)) FOR [TrangThai]
GO
ALTER TABLE [dbo].[ctkm_theo_hoadon] ADD  DEFAULT (N'AMOUNT') FOR [KieuGiam]
GO
ALTER TABLE [dbo].[ctkm_theo_sp] ADD  DEFAULT (N'PERCENT') FOR [KieuGiam]
GO
ALTER TABLE [dbo].[danhmucluachon] ADD  DEFAULT ((1)) FOR [ThuTuHienThi]
GO
ALTER TABLE [dbo].[giohang] ADD  DEFAULT (getdate()) FOR [NgayTao]
GO
ALTER TABLE [dbo].[hoadon] ADD  DEFAULT (N'Tại quán') FOR [LoaiDonHang]
GO
ALTER TABLE [dbo].[hoadon] ADD  DEFAULT ((0.00)) FOR [TongTien]
GO
ALTER TABLE [dbo].[hoadon] ADD  DEFAULT ((0.00)) FOR [TienGiamGia]
GO
ALTER TABLE [dbo].[hoadon] ADD  DEFAULT (N'Đã thanh toán') FOR [TrangThai]
GO
ALTER TABLE [dbo].[hoadon] ADD  DEFAULT (getdate()) FOR [NgayTao]
GO
ALTER TABLE [dbo].[hoadon] ADD  DEFAULT ((0)) FOR [PhiGiao]
GO
ALTER TABLE [dbo].[hoadon] ADD  DEFAULT (N'') FOR [HoTenNguoiNhan]
GO
ALTER TABLE [dbo].[hoadon] ADD  DEFAULT (N'') FOR [SdtNguoiNhan]
GO
ALTER TABLE [dbo].[hoadon] ADD  DEFAULT ((0)) FOR [TamTinh]
GO
ALTER TABLE [dbo].[hoadon] ADD  CONSTRAINT [DF_hoadon_PhuongThucThanhToan]  DEFAULT (N'COD') FOR [PhuongThucThanhToan]
GO
ALTER TABLE [dbo].[khachhang] ADD  DEFAULT ((0)) FOR [DiemTichLuy]
GO
ALTER TABLE [dbo].[khachhang] ADD  DEFAULT (N'Đồng') FOR [HangTV]
GO
ALTER TABLE [dbo].[khachhang] ADD  DEFAULT (getdate()) FOR [NgayTao]
GO
ALTER TABLE [dbo].[khachhang] ADD  DEFAULT ((1)) FOR [TrangThai]
GO
ALTER TABLE [dbo].[lichsudiem] ADD  DEFAULT (getdate()) FOR [NgayThucHien]
GO
ALTER TABLE [dbo].[LienHe] ADD  CONSTRAINT [DF_LienHe_NgayGui]  DEFAULT (getdate()) FOR [NgayGui]
GO
ALTER TABLE [dbo].[LienHe] ADD  CONSTRAINT [DF_LienHe_TrangThai]  DEFAULT (N'ChÆ°a xá»­ lĂ½') FOR [TrangThai]
GO
ALTER TABLE [dbo].[loaisanpham] ADD  DEFAULT ((1)) FOR [ThuTuHienThi]
GO
ALTER TABLE [dbo].[loimoikhaosat] ADD  DEFAULT (getdate()) FOR [ThoiGianGui]
GO
ALTER TABLE [dbo].[loimoikhaosat] ADD  DEFAULT (N'Chưa làm') FOR [TrangThai]
GO
ALTER TABLE [dbo].[nguyenlieu] ADD  DEFAULT ((0.00)) FOR [GiaVon]
GO
ALTER TABLE [dbo].[nhacungcap] ADD  DEFAULT ((1)) FOR [TrangThai]
GO
ALTER TABLE [dbo].[nhatkyhoatdong] ADD  DEFAULT (getdate()) FOR [ThoiGian]
GO
ALTER TABLE [dbo].[phanhoi] ADD  DEFAULT (getdate()) FOR [NgayGui]
GO
ALTER TABLE [dbo].[phanhoi] ADD  DEFAULT (N'Chờ xử lý') FOR [TrangThaiXL]
GO
ALTER TABLE [dbo].[phieunhap] ADD  DEFAULT (getdate()) FOR [NgayNhap]
GO
ALTER TABLE [dbo].[phieunhap] ADD  DEFAULT ((0.00)) FOR [TongTien]
GO
ALTER TABLE [dbo].[phieunhap] ADD  CONSTRAINT [DF_phieunhap_TrangThai]  DEFAULT (N'Chá» duyá»‡t') FOR [TrangThai]
GO
ALTER TABLE [dbo].[phieunhap] ADD  CONSTRAINT [DF_phieunhap_NguoiLap]  DEFAULT (N'') FOR [NguoiLap]
GO
ALTER TABLE [dbo].[sanpham] ADD  DEFAULT ((1)) FOR [TrangThai]
GO
ALTER TABLE [dbo].[sanpham] ADD  CONSTRAINT [DF_sanpham_SoLuongTon]  DEFAULT ((0)) FOR [SoLuongTon]
GO
ALTER TABLE [dbo].[taikhoan] ADD  DEFAULT ((1)) FOR [TrangThai]
GO
ALTER TABLE [dbo].[thanhtoan] ADD  DEFAULT (N'Tiền mặt') FOR [PhuongThuc]
GO
ALTER TABLE [dbo].[thanhtoan] ADD  DEFAULT (getdate()) FOR [ThoiGian]
GO
ALTER TABLE [dbo].[thanhtoan] ADD  DEFAULT ((0)) FOR [TrangThai]
GO
ALTER TABLE [dbo].[voucher] ADD  DEFAULT (N'PERCENT') FOR [PhanLoaiGiam]
GO
ALTER TABLE [dbo].[voucher] ADD  DEFAULT ((1)) FOR [TrangThai]
GO
ALTER TABLE [dbo].[voucher] ADD  CONSTRAINT [DF_voucher_DonToiThieu]  DEFAULT ((0)) FOR [DonToiThieu]
GO
ALTER TABLE [dbo].[voucher] ADD  CONSTRAINT [DF_voucher_SoLuongToiDa]  DEFAULT ((100)) FOR [SoLuongToiDa]
GO
ALTER TABLE [dbo].[voucher] ADD  CONSTRAINT [DF_voucher_SoLuongDaDung]  DEFAULT ((0)) FOR [SoLuongDaDung]
GO
ALTER TABLE [dbo].[bienthesanpham]  WITH CHECK ADD  CONSTRAINT [fk_bienthe_sanpham] FOREIGN KEY([MaSP])
REFERENCES [dbo].[sanpham] ([MaSP])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[bienthesanpham] CHECK CONSTRAINT [fk_bienthe_sanpham]
GO
ALTER TABLE [dbo].[calam]  WITH CHECK ADD  CONSTRAINT [fk_calam_nhanvien] FOREIGN KEY([MaNV])
REFERENCES [dbo].[nhanvien] ([MaNV])
GO
ALTER TABLE [dbo].[calam] CHECK CONSTRAINT [fk_calam_nhanvien]
GO
ALTER TABLE [dbo].[cauhoikhaosat]  WITH CHECK ADD  CONSTRAINT [fk_cauhoi_khaosat] FOREIGN KEY([MaKhaoSat])
REFERENCES [dbo].[khaosat] ([MaKhaoSat])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[cauhoikhaosat] CHECK CONSTRAINT [fk_cauhoi_khaosat]
GO
ALTER TABLE [dbo].[cautraloi]  WITH CHECK ADD  CONSTRAINT [fk_cautraloi_cauhoi] FOREIGN KEY([MaCauHoi])
REFERENCES [dbo].[cauhoikhaosat] ([MaCauHoi])
GO
ALTER TABLE [dbo].[cautraloi] CHECK CONSTRAINT [fk_cautraloi_cauhoi]
GO
ALTER TABLE [dbo].[cautraloi]  WITH CHECK ADD  CONSTRAINT [fk_cautraloi_danhmuc] FOREIGN KEY([MaDanhMuc])
REFERENCES [dbo].[danhmucluachon] ([MaDanhMuc])
GO
ALTER TABLE [dbo].[cautraloi] CHECK CONSTRAINT [fk_cautraloi_danhmuc]
GO
ALTER TABLE [dbo].[cautraloi]  WITH CHECK ADD  CONSTRAINT [fk_cautraloi_loimoi] FOREIGN KEY([MaLoiMoi])
REFERENCES [dbo].[loimoikhaosat] ([MaLoiMoi])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[cautraloi] CHECK CONSTRAINT [fk_cautraloi_loimoi]
GO
ALTER TABLE [dbo].[chitietgiohang]  WITH CHECK ADD  CONSTRAINT [fk_ctgh_giohang] FOREIGN KEY([MaGioHang])
REFERENCES [dbo].[giohang] ([MaGioHang])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[chitietgiohang] CHECK CONSTRAINT [fk_ctgh_giohang]
GO
ALTER TABLE [dbo].[chitietgiohang]  WITH CHECK ADD  CONSTRAINT [fk_ctgh_sanpham] FOREIGN KEY([MaSP])
REFERENCES [dbo].[sanpham] ([MaSP])
GO
ALTER TABLE [dbo].[chitietgiohang] CHECK CONSTRAINT [fk_ctgh_sanpham]
GO
ALTER TABLE [dbo].[chitietgiohang_topping]  WITH CHECK ADD  CONSTRAINT [chitietgiohang_topping_ibfk_1] FOREIGN KEY([MaCTGH])
REFERENCES [dbo].[chitietgiohang] ([MaCTGH])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[chitietgiohang_topping] CHECK CONSTRAINT [chitietgiohang_topping_ibfk_1]
GO
ALTER TABLE [dbo].[chitietgiohang_topping]  WITH CHECK ADD  CONSTRAINT [chitietgiohang_topping_ibfk_2] FOREIGN KEY([MaSP])
REFERENCES [dbo].[sanpham] ([MaSP])
GO
ALTER TABLE [dbo].[chitietgiohang_topping] CHECK CONSTRAINT [chitietgiohang_topping_ibfk_2]
GO
ALTER TABLE [dbo].[chitiethoadon]  WITH CHECK ADD  CONSTRAINT [fk_cthd_hoadon] FOREIGN KEY([MaHD])
REFERENCES [dbo].[hoadon] ([MaHD])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[chitiethoadon] CHECK CONSTRAINT [fk_cthd_hoadon]
GO
ALTER TABLE [dbo].[chitiethoadon]  WITH CHECK ADD  CONSTRAINT [fk_cthd_sanpham] FOREIGN KEY([MaSP])
REFERENCES [dbo].[sanpham] ([MaSP])
GO
ALTER TABLE [dbo].[chitiethoadon] CHECK CONSTRAINT [fk_cthd_sanpham]
GO
ALTER TABLE [dbo].[chitiethoadon_topping]  WITH CHECK ADD  CONSTRAINT [chitiethoadon_topping_ibfk_1] FOREIGN KEY([MaCTHD])
REFERENCES [dbo].[chitiethoadon] ([MaCTHD])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[chitiethoadon_topping] CHECK CONSTRAINT [chitiethoadon_topping_ibfk_1]
GO
ALTER TABLE [dbo].[chitiethoadon_topping]  WITH CHECK ADD  CONSTRAINT [chitiethoadon_topping_ibfk_2] FOREIGN KEY([MaSP])
REFERENCES [dbo].[sanpham] ([MaSP])
GO
ALTER TABLE [dbo].[chitiethoadon_topping] CHECK CONSTRAINT [chitiethoadon_topping_ibfk_2]
GO
ALTER TABLE [dbo].[chitietphieunhap]  WITH CHECK ADD  CONSTRAINT [fk_ctpn_nguyenlieu] FOREIGN KEY([MaNL])
REFERENCES [dbo].[nguyenlieu] ([MaNL])
GO
ALTER TABLE [dbo].[chitietphieunhap] CHECK CONSTRAINT [fk_ctpn_nguyenlieu]
GO
ALTER TABLE [dbo].[chitietphieunhap]  WITH CHECK ADD  CONSTRAINT [fk_ctpn_phieunhap] FOREIGN KEY([MaPN])
REFERENCES [dbo].[phieunhap] ([MaPN])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[chitietphieunhap] CHECK CONSTRAINT [fk_ctpn_phieunhap]
GO
ALTER TABLE [dbo].[chitietphieunhap]  WITH CHECK ADD  CONSTRAINT [fk_ctpn_sanpham] FOREIGN KEY([MaSP])
REFERENCES [dbo].[sanpham] ([MaSP])
GO
ALTER TABLE [dbo].[chitietphieunhap] CHECK CONSTRAINT [fk_ctpn_sanpham]
GO
ALTER TABLE [dbo].[ctkm_theo_hoadon]  WITH CHECK ADD  CONSTRAINT [fk_ktkm_hoadon_ctkm] FOREIGN KEY([MaCTKM])
REFERENCES [dbo].[chitietkm] ([MaCTKM])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[ctkm_theo_hoadon] CHECK CONSTRAINT [fk_ktkm_hoadon_ctkm]
GO
ALTER TABLE [dbo].[ctkm_theo_sp]  WITH CHECK ADD  CONSTRAINT [fk_ctkm_sp_ctkm] FOREIGN KEY([MaCTKM])
REFERENCES [dbo].[chitietkm] ([MaCTKM])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[ctkm_theo_sp] CHECK CONSTRAINT [fk_ctkm_sp_ctkm]
GO
ALTER TABLE [dbo].[ctkm_theo_sp]  WITH CHECK ADD  CONSTRAINT [fk_ctkm_sp_sanpham] FOREIGN KEY([MaSP])
REFERENCES [dbo].[sanpham] ([MaSP])
GO
ALTER TABLE [dbo].[ctkm_theo_sp] CHECK CONSTRAINT [fk_ctkm_sp_sanpham]
GO
ALTER TABLE [dbo].[danhmucluachon]  WITH CHECK ADD  CONSTRAINT [fk_danhmuc_cauhoi] FOREIGN KEY([MaCauHoi])
REFERENCES [dbo].[cauhoikhaosat] ([MaCauHoi])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[danhmucluachon] CHECK CONSTRAINT [fk_danhmuc_cauhoi]
GO
ALTER TABLE [dbo].[giohang]  WITH CHECK ADD  CONSTRAINT [fk_giohang_khachhang] FOREIGN KEY([MaKH])
REFERENCES [dbo].[khachhang] ([MaKH])
GO
ALTER TABLE [dbo].[giohang] CHECK CONSTRAINT [fk_giohang_khachhang]
GO
ALTER TABLE [dbo].[hoadon]  WITH CHECK ADD  CONSTRAINT [fk_hoadon_calam] FOREIGN KEY([MaCaLam])
REFERENCES [dbo].[calam] ([MaCaLam])
GO
ALTER TABLE [dbo].[hoadon] CHECK CONSTRAINT [fk_hoadon_calam]
GO
ALTER TABLE [dbo].[hoadon]  WITH CHECK ADD  CONSTRAINT [fk_hoadon_khachhang] FOREIGN KEY([MaKH])
REFERENCES [dbo].[khachhang] ([MaKH])
GO
ALTER TABLE [dbo].[hoadon] CHECK CONSTRAINT [fk_hoadon_khachhang]
GO
ALTER TABLE [dbo].[hoadon]  WITH CHECK ADD  CONSTRAINT [fk_hoadon_nhanvien] FOREIGN KEY([MaNV])
REFERENCES [dbo].[nhanvien] ([MaNV])
GO
ALTER TABLE [dbo].[hoadon] CHECK CONSTRAINT [fk_hoadon_nhanvien]
GO
ALTER TABLE [dbo].[hoadon]  WITH CHECK ADD  CONSTRAINT [fk_hoadon_voucher] FOREIGN KEY([MaVoucher])
REFERENCES [dbo].[voucher] ([MaVoucher])
GO
ALTER TABLE [dbo].[hoadon] CHECK CONSTRAINT [fk_hoadon_voucher]
GO
ALTER TABLE [dbo].[voucher] WITH CHECK ADD CONSTRAINT [FK_Voucher_KhachHang_MaKH] FOREIGN KEY([MaKH])
REFERENCES [dbo].[khachhang] ([MaKH])
GO
CREATE NONCLUSTERED INDEX [IX_Voucher_MaKH] ON [dbo].[voucher] ([MaKH])
GO
ALTER TABLE [dbo].[khaosat]  WITH CHECK ADD  CONSTRAINT [fk_khaosat_taikhoan] FOREIGN KEY([MaTaiKhoan])
REFERENCES [dbo].[taikhoan] ([MaTaiKhoan])
GO
ALTER TABLE [dbo].[khaosat] CHECK CONSTRAINT [fk_khaosat_taikhoan]
GO
ALTER TABLE [dbo].[lichsudiem]  WITH CHECK ADD  CONSTRAINT [fk_lsd_hoadon] FOREIGN KEY([MaHD])
REFERENCES [dbo].[hoadon] ([MaHD])
GO
ALTER TABLE [dbo].[lichsudiem] CHECK CONSTRAINT [fk_lsd_hoadon]
GO
ALTER TABLE [dbo].[lichsudiem]  WITH CHECK ADD  CONSTRAINT [fk_lsd_khachhang] FOREIGN KEY([MaKH])
REFERENCES [dbo].[khachhang] ([MaKH])
GO
ALTER TABLE [dbo].[lichsudiem] CHECK CONSTRAINT [fk_lsd_khachhang]
GO
ALTER TABLE [dbo].[loimoikhaosat]  WITH CHECK ADD  CONSTRAINT [fk_loimoi_khachhang] FOREIGN KEY([MaKH])
REFERENCES [dbo].[khachhang] ([MaKH])
GO
ALTER TABLE [dbo].[loimoikhaosat] CHECK CONSTRAINT [fk_loimoi_khachhang]
GO
ALTER TABLE [dbo].[loimoikhaosat]  WITH CHECK ADD  CONSTRAINT [fk_loimoi_khaosat] FOREIGN KEY([MaKhaoSat])
REFERENCES [dbo].[khaosat] ([MaKhaoSat])
GO
ALTER TABLE [dbo].[loimoikhaosat] CHECK CONSTRAINT [fk_loimoi_khaosat]
GO
ALTER TABLE [dbo].[nhatkyhoatdong]  WITH CHECK ADD  CONSTRAINT [fk_nhatky_taikhoan] FOREIGN KEY([MaTaiKhoan])
REFERENCES [dbo].[taikhoan] ([MaTaiKhoan])
GO
ALTER TABLE [dbo].[nhatkyhoatdong] CHECK CONSTRAINT [fk_nhatky_taikhoan]
GO
ALTER TABLE [dbo].[phanhoi]  WITH CHECK ADD  CONSTRAINT [fk_phanhoi_khachhang] FOREIGN KEY([MaKH])
REFERENCES [dbo].[khachhang] ([MaKH])
GO
ALTER TABLE [dbo].[phanhoi] CHECK CONSTRAINT [fk_phanhoi_khachhang]
GO
ALTER TABLE [dbo].[phanhoi]  WITH CHECK ADD  CONSTRAINT [fk_phanhoi_sanpham] FOREIGN KEY([MaSP])
REFERENCES [dbo].[sanpham] ([MaSP])
GO
ALTER TABLE [dbo].[phanhoi] CHECK CONSTRAINT [fk_phanhoi_sanpham]
GO
ALTER TABLE [dbo].[phieunhap]  WITH CHECK ADD  CONSTRAINT [fk_phieunhap_ncc] FOREIGN KEY([MaNCC])
REFERENCES [dbo].[nhacungcap] ([MaNCC])
GO
ALTER TABLE [dbo].[phieunhap] CHECK CONSTRAINT [fk_phieunhap_ncc]
GO
ALTER TABLE [dbo].[phieunhap]  WITH CHECK ADD  CONSTRAINT [fk_phieunhap_nguoiduyet] FOREIGN KEY([NguoiDuyetId])
REFERENCES [dbo].[taikhoan] ([MaTaiKhoan])
GO
ALTER TABLE [dbo].[phieunhap] CHECK CONSTRAINT [fk_phieunhap_nguoiduyet]
GO
ALTER TABLE [dbo].[phieunhap]  WITH CHECK ADD  CONSTRAINT [fk_phieunhap_nhanvien] FOREIGN KEY([MaNV])
REFERENCES [dbo].[nhanvien] ([MaNV])
GO
ALTER TABLE [dbo].[phieunhap] CHECK CONSTRAINT [fk_phieunhap_nhanvien]
GO
ALTER TABLE [dbo].[sanpham]  WITH CHECK ADD  CONSTRAINT [fk_sanpham_loaisp] FOREIGN KEY([MaLoaiSP])
REFERENCES [dbo].[loaisanpham] ([MaLoaiSP])
GO
ALTER TABLE [dbo].[sanpham] CHECK CONSTRAINT [fk_sanpham_loaisp]
GO
ALTER TABLE [dbo].[taikhoan]  WITH CHECK ADD  CONSTRAINT [fk_taikhoan_vaitro] FOREIGN KEY([MaVaiTro])
REFERENCES [dbo].[vaitro] ([MaVaiTro])
GO
ALTER TABLE [dbo].[taikhoan] CHECK CONSTRAINT [fk_taikhoan_vaitro]
GO
ALTER TABLE [dbo].[thanhtoan]  WITH CHECK ADD  CONSTRAINT [fk_thanhtoan_hoadon] FOREIGN KEY([MaHD])
REFERENCES [dbo].[hoadon] ([MaHD])
GO
ALTER TABLE [dbo].[thanhtoan] CHECK CONSTRAINT [fk_thanhtoan_hoadon]
GO
ALTER TABLE [dbo].[phanhoi]  WITH CHECK ADD CHECK  (([DanhGia]>=(1) AND [DanhGia]<=(5)))
GO


IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'fk_cthd_bienthe')
BEGIN
    ALTER TABLE [dbo].[chitiethoadon] WITH CHECK ADD CONSTRAINT [fk_cthd_bienthe] FOREIGN KEY([MaBienThe])
    REFERENCES [dbo].[bienthesanpham] ([MaBienThe]);
    ALTER TABLE [dbo].[chitiethoadon] CHECK CONSTRAINT [fk_cthd_bienthe];
END
GO

IF EXISTS
(
    SELECT 1 FROM sys.tables
    WHERE [name] COLLATE Latin1_General_100_BIN2 = N'chitiethoadon'
)
    EXEC sys.sp_rename N'dbo.chitiethoadon', N'ChiTietHoaDon';
IF EXISTS
(
    SELECT 1 FROM sys.tables
    WHERE [name] COLLATE Latin1_General_100_BIN2 = N'chitiethoadon_topping'
)
    EXEC sys.sp_rename N'dbo.chitiethoadon_topping', N'ChiTietHoaDon_Topping';
IF EXISTS
(
    SELECT 1 FROM sys.tables
    WHERE [name] COLLATE Latin1_General_100_BIN2 = N'phanhoi'
)
    EXEC sys.sp_rename N'dbo.phanhoi', N'PhanHoi';
GO

-- =====================================================================
-- Expanded schema and demo data: all sections below run as part of this setup.
-- =====================================================================

-- Admin reply fields added after the original feedback table was created.
IF COL_LENGTH(N'dbo.PhanHoi', N'PhanHoiQuanTri') IS NULL
    ALTER TABLE dbo.PhanHoi ADD PhanHoiQuanTri nvarchar(2000) NULL;
IF COL_LENGTH(N'dbo.PhanHoi', N'NgayPhanHoiQuanTri') IS NULL
    ALTER TABLE dbo.PhanHoi ADD NgayPhanHoiQuanTri datetime2 NULL;
GO

-- >>> Promotion, voucher and order discount schema
-- ============================================================================
-- Cập nhật CSDL: Chương trình Khuyến mãi & Voucher (SSMS - Idempotent)
-- ============================================================================
SET NOCOUNT ON;
GO

-- 1. Bảng ChuongTrinhKhuyenMai (promotions)
IF OBJECT_ID(N'[dbo].[ChuongTrinhKhuyenMai]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChuongTrinhKhuyenMai](
        [MaCTKM] [int] IDENTITY(1,1) NOT NULL,
        [TenCTKM] [nvarchar](150) NOT NULL,
        [MoTa] [nvarchar](500) NULL,
        [NgayBatDau] [datetime2](7) NULL,
        [NgayKetThuc] [datetime2](7) NULL,
        [Status] [nvarchar](20) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_Status] DEFAULT (N'active'),
        [DiscountType] [nvarchar](30) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_DiscountType] DEFAULT (N'percent'),
        [DiscountValue] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_DiscountValue] DEFAULT (0),
        [MaxDiscountAmount] [decimal](12, 2) NULL,
        [MinOrderAmount] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_MinOrderAmount] DEFAULT (0),
        [TrangThai] [bit] NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_TrangThai] DEFAULT (1),
        CONSTRAINT [PK_ChuongTrinhKhuyenMai] PRIMARY KEY CLUSTERED ([MaCTKM] ASC)
    );
END
GO

IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'Status') IS NULL
    ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [Status] [nvarchar](20) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_Status] DEFAULT (N'active');
IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'DiscountType') IS NULL
    ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [DiscountType] [nvarchar](30) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_DiscountType] DEFAULT (N'percent');
IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'DiscountValue') IS NULL
    ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [DiscountValue] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_DiscountValue] DEFAULT (0);
IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'MaxDiscountAmount') IS NULL
    ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [MaxDiscountAmount] [decimal](12, 2) NULL;
IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'MinOrderAmount') IS NULL
    ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [MinOrderAmount] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChuongTrinhKhuyenMai_MinOrderAmount] DEFAULT (0);
IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'OrderDiscountValue') IS NULL
    ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [OrderDiscountValue] [decimal](12, 2) NULL;
IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'OrderMinOrderAmount') IS NULL
    ALTER TABLE [dbo].[ChuongTrinhKhuyenMai] ADD [OrderMinOrderAmount] [decimal](12, 2) NULL;

EXEC(N'
    UPDATE [dbo].[ChuongTrinhKhuyenMai]
    SET [OrderDiscountValue] = [DiscountValue],
        [OrderMinOrderAmount] = [MinOrderAmount],
        [DiscountType] = N''percent'',
        [DiscountValue] = 0,
        [MinOrderAmount] = 0
    WHERE [DiscountType] = N''order_threshold''
      AND [OrderDiscountValue] IS NULL;
');
GO

IF OBJECT_ID(N'[dbo].[ChuongTrinhKhuyenMaiMucHoaDon]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChuongTrinhKhuyenMaiMucHoaDon](
        [MaMucGiamHD] [int] IDENTITY(1,1) NOT NULL,
        [MaCTKM] [int] NOT NULL,
        [MinOrderAmount] [decimal](12, 2) NOT NULL,
        [DiscountAmount] [decimal](12, 2) NOT NULL,
        CONSTRAINT [PK_ChuongTrinhKhuyenMaiMucHoaDon] PRIMARY KEY CLUSTERED ([MaMucGiamHD] ASC),
        CONSTRAINT [FK_ChuongTrinhKhuyenMaiMucHoaDon_ChuongTrinhKhuyenMai] FOREIGN KEY([MaCTKM]) REFERENCES [dbo].[ChuongTrinhKhuyenMai]([MaCTKM]) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_ChuongTrinhKhuyenMaiMucHoaDon_MaCTKM_MinOrderAmount'
      AND object_id = OBJECT_ID(N'[dbo].[ChuongTrinhKhuyenMaiMucHoaDon]'))
    CREATE UNIQUE INDEX [IX_ChuongTrinhKhuyenMaiMucHoaDon_MaCTKM_MinOrderAmount]
        ON [dbo].[ChuongTrinhKhuyenMaiMucHoaDon]([MaCTKM], [MinOrderAmount]);
GO

INSERT INTO [dbo].[ChuongTrinhKhuyenMaiMucHoaDon] ([MaCTKM], [MinOrderAmount], [DiscountAmount])
SELECT program.[MaCTKM],
       COALESCE(program.[OrderMinOrderAmount], program.[MinOrderAmount]),
       COALESCE(program.[OrderDiscountValue], program.[DiscountValue])
FROM [dbo].[ChuongTrinhKhuyenMai] AS program
WHERE COALESCE(program.[OrderDiscountValue],
        CASE WHEN program.[DiscountType] = N'order_threshold' THEN program.[DiscountValue] END) > 0
  AND COALESCE(program.[OrderMinOrderAmount],
        CASE WHEN program.[DiscountType] = N'order_threshold' THEN program.[MinOrderAmount] END) > 0
  AND NOT EXISTS (
      SELECT 1
      FROM [dbo].[ChuongTrinhKhuyenMaiMucHoaDon] AS tier
      WHERE tier.[MaCTKM] = program.[MaCTKM]
        AND tier.[MinOrderAmount] = COALESCE(program.[OrderMinOrderAmount], program.[MinOrderAmount])
        AND tier.[DiscountAmount] = COALESCE(program.[OrderDiscountValue], program.[DiscountValue])
  );
GO

UPDATE program
SET [OrderDiscountValue] = NULL,
    [OrderMinOrderAmount] = NULL
FROM [dbo].[ChuongTrinhKhuyenMai] AS program
WHERE EXISTS (
    SELECT 1
    FROM [dbo].[ChuongTrinhKhuyenMaiMucHoaDon] AS tier
    WHERE tier.[MaCTKM] = program.[MaCTKM]
      AND tier.[MinOrderAmount] = COALESCE(program.[OrderMinOrderAmount], program.[MinOrderAmount])
);
GO

-- 2. Mở rộng bảng Voucher
IF COL_LENGTH(N'dbo.Voucher', N'MaCTKM') IS NULL
    ALTER TABLE [dbo].[Voucher] ADD [MaCTKM] [int] NULL;
IF COL_LENGTH(N'dbo.Voucher', N'LoaiGiamGia') IS NULL
BEGIN
    ALTER TABLE [dbo].[Voucher] ADD [LoaiGiamGia] [int] NOT NULL CONSTRAINT [DF_Voucher_LoaiGiamGia] DEFAULT (1);
    EXEC(N'UPDATE [dbo].[Voucher] SET [LoaiGiamGia] = CASE WHEN UPPER(ISNULL([PhanLoaiGiam], ''PERCENT'')) = ''AMOUNT'' THEN 2 ELSE 1 END');
END
IF COL_LENGTH(N'dbo.Voucher', N'UsageType') IS NULL
BEGIN
    ALTER TABLE [dbo].[Voucher] ADD [UsageType] [nvarchar](10) NOT NULL CONSTRAINT [DF_Voucher_UsageType] DEFAULT (N'multi');
    EXEC(N'UPDATE [dbo].[Voucher] SET [UsageType] = CASE WHEN [SoLuongToiDa] = 1 THEN N''single'' ELSE N''multi'' END');
END
IF COL_LENGTH(N'dbo.Voucher', N'IsRedeemableByPoints') IS NULL
    ALTER TABLE [dbo].[Voucher] ADD [IsRedeemableByPoints] [bit] NOT NULL CONSTRAINT [DF_Voucher_IsRedeemableByPoints] DEFAULT (0);
IF COL_LENGTH(N'dbo.Voucher', N'PointsCost') IS NULL
    ALTER TABLE [dbo].[Voucher] ADD [PointsCost] [int] NOT NULL CONSTRAINT [DF_Voucher_PointsCost] DEFAULT (0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Voucher_ChuongTrinhKhuyenMai')
BEGIN
    ALTER TABLE [dbo].[Voucher] WITH CHECK
    ADD CONSTRAINT [FK_Voucher_ChuongTrinhKhuyenMai]
    FOREIGN KEY([MaCTKM]) REFERENCES [dbo].[ChuongTrinhKhuyenMai]([MaCTKM]) ON DELETE SET NULL;
END
GO

-- 3. Bảng KhuyenMaiSanPham (promotion_products)
IF OBJECT_ID(N'[dbo].[KhuyenMaiSanPham]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[KhuyenMaiSanPham](
        [MaKMSP] [int] IDENTITY(1,1) NOT NULL,
        [MaCTKM] [int] NULL,
        [MaVoucher] [int] NULL,
        [MaSP] [int] NOT NULL,
        [LoaiGiamGia] [int] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_LoaiGiamGia] DEFAULT (1),
        [GiaTriGiam] [decimal](12, 2) NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_GiaTriGiam] DEFAULT (0),
        [ShowOnStorefront] [bit] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_ShowOnStorefront] DEFAULT (1),
        [SortOrder] [int] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_SortOrder] DEFAULT (0),
        [TrangThai] [bit] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_TrangThai] DEFAULT (1),
        CONSTRAINT [PK_KhuyenMaiSanPham] PRIMARY KEY CLUSTERED ([MaKMSP] ASC),
        CONSTRAINT [FK_KhuyenMaiSanPham_ChuongTrinhKhuyenMai] FOREIGN KEY([MaCTKM]) REFERENCES [dbo].[ChuongTrinhKhuyenMai]([MaCTKM]) ON DELETE SET NULL,
        CONSTRAINT [FK_KhuyenMaiSanPham_Voucher] FOREIGN KEY([MaVoucher]) REFERENCES [dbo].[Voucher]([MaVoucher]) ON DELETE SET NULL,
        CONSTRAINT [FK_KhuyenMaiSanPham_SanPham] FOREIGN KEY([MaSP]) REFERENCES [dbo].[SanPham]([MaSP]) ON DELETE CASCADE
    );
END
GO

IF COL_LENGTH(N'dbo.KhuyenMaiSanPham', N'ShowOnStorefront') IS NULL
    ALTER TABLE [dbo].[KhuyenMaiSanPham] ADD [ShowOnStorefront] [bit] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_ShowOnStorefront] DEFAULT (1);
IF COL_LENGTH(N'dbo.KhuyenMaiSanPham', N'SortOrder') IS NULL
    ALTER TABLE [dbo].[KhuyenMaiSanPham] ADD [SortOrder] [int] NOT NULL CONSTRAINT [DF_KhuyenMaiSanPham_SortOrder] DEFAULT (0);
GO

-- 4. Bảng HoaDon & ChiTietHoaDon (snapshot)
IF COL_LENGTH(N'dbo.HoaDon', N'MaCTKM') IS NULL
    ALTER TABLE [dbo].[HoaDon] ADD [MaCTKM] [int] NULL;

DECLARE @LegacyPromotionForeignKey sysname;
SELECT TOP (1) @LegacyPromotionForeignKey = fk.name
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
WHERE fk.parent_object_id = OBJECT_ID(N'[dbo].[HoaDon]')
  AND COL_NAME(fkc.parent_object_id, fkc.parent_column_id) = N'MaCTKM'
  AND OBJECT_NAME(fkc.referenced_object_id) IN (N'chitietkm', N'ChiTietKM');
IF @LegacyPromotionForeignKey IS NOT NULL
BEGIN
    DECLARE @DropLegacyPromotionForeignKeySql nvarchar(500) =
        N'ALTER TABLE [dbo].[HoaDon] DROP CONSTRAINT ' + QUOTENAME(@LegacyPromotionForeignKey);
    EXEC sys.sp_executesql @DropLegacyPromotionForeignKeySql;
END;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HoaDon_ChuongTrinhKhuyenMai')
    ALTER TABLE [dbo].[HoaDon] WITH CHECK ADD CONSTRAINT [FK_HoaDon_ChuongTrinhKhuyenMai] FOREIGN KEY([MaCTKM]) REFERENCES [dbo].[ChuongTrinhKhuyenMai]([MaCTKM]);
GO

IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'OriginalPrice') IS NULL
    ALTER TABLE [dbo].[ChiTietHoaDon] ADD [OriginalPrice] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChiTietHoaDon_OriginalPrice] DEFAULT (0);
IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'DiscountAmount') IS NULL
    ALTER TABLE [dbo].[ChiTietHoaDon] ADD [DiscountAmount] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChiTietHoaDon_DiscountAmount] DEFAULT (0);
IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'FinalPrice') IS NULL
    ALTER TABLE [dbo].[ChiTietHoaDon] ADD [FinalPrice] [decimal](12, 2) NOT NULL CONSTRAINT [DF_ChiTietHoaDon_FinalPrice] DEFAULT (0);
IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'PromotionId') IS NULL
    ALTER TABLE [dbo].[ChiTietHoaDon] ADD [PromotionId] [int] NULL;
IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'VoucherId') IS NULL
    ALTER TABLE [dbo].[ChiTietHoaDon] ADD [VoucherId] [int] NULL;
GO


-- Required by current promotion management and seeding logic.
IF COL_LENGTH(N'dbo.ChuongTrinhKhuyenMai', N'ApplicationScope') IS NULL
    ALTER TABLE dbo.ChuongTrinhKhuyenMai ADD ApplicationScope nvarchar(20) NOT NULL CONSTRAINT DF_ChuongTrinhKhuyenMai_ApplicationScope DEFAULT N'product' WITH VALUES;
GO

-- >>> Survey audience and response schema
USE CoffeeShopDb;
GO

SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.KhaoSat', N'U') IS NULL
    BEGIN
        ;THROW 51001, N'Khong tim thay bang dbo.KhaoSat trong database hien tai.', 1;
    END;

    IF COL_LENGTH(N'dbo.KhaoSat', N'DoiTuong') IS NULL
    BEGIN
        ALTER TABLE dbo.KhaoSat
            ADD [DoiTuong] NVARCHAR(20) NOT NULL
                CONSTRAINT [DF_KhaoSat_DoiTuong] DEFAULT (N'TatCa') WITH VALUES;
    END;

    IF COL_LENGTH(N'dbo.CauHoiKhaoSat', N'ThuTu') IS NULL
        ALTER TABLE dbo.CauHoiKhaoSat ADD [ThuTu] INT NULL;

    EXEC sys.sp_executesql N'
        ;WITH OrderedQuestions AS
        (
            SELECT [MaCauHoi], ROW_NUMBER() OVER (PARTITION BY [MaKhaoSat] ORDER BY [MaCauHoi]) AS [QuestionOrder]
            FROM dbo.CauHoiKhaoSat
        )
        UPDATE question
        SET [ThuTu] = ordered.[QuestionOrder]
        FROM dbo.CauHoiKhaoSat AS question
        INNER JOIN OrderedQuestions AS ordered ON ordered.[MaCauHoi] = question.[MaCauHoi];';

    EXEC sys.sp_executesql N'ALTER TABLE dbo.CauHoiKhaoSat ALTER COLUMN [ThuTu] INT NOT NULL;';

    UPDATE dbo.CauHoiKhaoSat
    SET [LoaiCauHoi] = CASE [LoaiCauHoi]
        WHEN N'TRAC_NGHIEM' THEN N'SAO'
        WHEN N'TEXT' THEN N'TU_LUAN'
        ELSE [LoaiCauHoi]
    END
    WHERE [LoaiCauHoi] IN (N'TRAC_NGHIEM', N'TEXT');

    IF OBJECT_ID(N'dbo.DoiTuongKhaoSat', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.DoiTuongKhaoSat
        (
            [MaKhaoSat] INT NOT NULL,
            [MaKH] INT NOT NULL,
            CONSTRAINT [PK_DoiTuongKhaoSat] PRIMARY KEY ([MaKhaoSat], [MaKH]),
            CONSTRAINT [FK_DoiTuongKhaoSat_KhaoSat_MaKhaoSat]
                FOREIGN KEY ([MaKhaoSat]) REFERENCES dbo.KhaoSat ([MaKhaoSat]) ON DELETE CASCADE,
            CONSTRAINT [FK_DoiTuongKhaoSat_KhachHang_MaKH]
                FOREIGN KEY ([MaKH]) REFERENCES dbo.KhachHang ([MaKH])
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_DoiTuongKhaoSat_MaKH' AND [object_id] = OBJECT_ID(N'dbo.DoiTuongKhaoSat'))
        CREATE INDEX [IX_DoiTuongKhaoSat_MaKH] ON dbo.DoiTuongKhaoSat ([MaKH]);

    IF OBJECT_ID(N'dbo.LuotThamGiaKhaoSat', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LuotThamGiaKhaoSat
        (
            [MaLuotTraLoi] INT IDENTITY(1,1) NOT NULL,
            [MaKhaoSat] INT NOT NULL,
            [MaKH] INT NOT NULL,
            [NgayHoanThanh] DATETIME2 NOT NULL,
            CONSTRAINT [PK_LuotThamGiaKhaoSat] PRIMARY KEY ([MaLuotTraLoi]),
            CONSTRAINT [FK_LuotThamGiaKhaoSat_KhaoSat_MaKhaoSat]
                FOREIGN KEY ([MaKhaoSat]) REFERENCES dbo.KhaoSat ([MaKhaoSat]) ON DELETE CASCADE,
            CONSTRAINT [FK_LuotThamGiaKhaoSat_KhachHang_MaKH]
                FOREIGN KEY ([MaKH]) REFERENCES dbo.KhachHang ([MaKH])
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_LuotThamGiaKhaoSat_MaKH' AND [object_id] = OBJECT_ID(N'dbo.LuotThamGiaKhaoSat'))
        CREATE INDEX [IX_LuotThamGiaKhaoSat_MaKH] ON dbo.LuotThamGiaKhaoSat ([MaKH]);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_LuotThamGiaKhaoSat_MaKhaoSat_MaKH' AND [object_id] = OBJECT_ID(N'dbo.LuotThamGiaKhaoSat'))
        CREATE UNIQUE INDEX [IX_LuotThamGiaKhaoSat_MaKhaoSat_MaKH]
            ON dbo.LuotThamGiaKhaoSat ([MaKhaoSat], [MaKH]);

    IF OBJECT_ID(N'dbo.DapAnLuaChonKhaoSat', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.DapAnLuaChonKhaoSat
        (
            [MaLuaChon] INT IDENTITY(1,1) NOT NULL,
            [MaCauHoi] INT NOT NULL,
            [NoiDung] NVARCHAR(255) NOT NULL,
            [ThuTu] INT NOT NULL,
            CONSTRAINT [PK_DapAnLuaChonKhaoSat] PRIMARY KEY ([MaLuaChon]),
            CONSTRAINT [FK_DapAnLuaChonKhaoSat_CauHoiKhaoSat_MaCauHoi]
                FOREIGN KEY ([MaCauHoi]) REFERENCES dbo.CauHoiKhaoSat ([MaCauHoi]) ON DELETE CASCADE
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_DapAnLuaChonKhaoSat_MaCauHoi' AND [object_id] = OBJECT_ID(N'dbo.DapAnLuaChonKhaoSat'))
        CREATE INDEX [IX_DapAnLuaChonKhaoSat_MaCauHoi] ON dbo.DapAnLuaChonKhaoSat ([MaCauHoi]);

    IF COL_LENGTH(N'dbo.CauTraLoi', N'MaLuotTraLoi') IS NULL
        ALTER TABLE dbo.CauTraLoi ADD [MaLuotTraLoi] INT NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_CauTraLoi_MaLuotTraLoi' AND [object_id] = OBJECT_ID(N'dbo.CauTraLoi'))
        CREATE INDEX [IX_CauTraLoi_MaLuotTraLoi] ON dbo.CauTraLoi ([MaLuotTraLoi]);

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_CauTraLoi_LuotThamGiaKhaoSat_MaLuotTraLoi')
        ALTER TABLE dbo.CauTraLoi
            ADD CONSTRAINT [FK_CauTraLoi_LuotThamGiaKhaoSat_MaLuotTraLoi]
                FOREIGN KEY ([MaLuotTraLoi]) REFERENCES dbo.LuotThamGiaKhaoSat ([MaLuotTraLoi]);

    COMMIT TRANSACTION;
    PRINT N'Da kiem tra/cap nhat schema khao sat va luot tham gia.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO



-- >>> Legacy survey answer compatibility
IF OBJECT_ID(N'dbo.CauTraLoi', N'U') IS NOT NULL
    AND COL_LENGTH(N'dbo.CauTraLoi', N'MaLoiMoi') IS NOT NULL
    AND EXISTS
    (
        SELECT 1
        FROM sys.columns
        WHERE [object_id] = OBJECT_ID(N'dbo.CauTraLoi')
            AND [name] = N'MaLoiMoi'
            AND [is_nullable] = 0
    )
BEGIN
    ALTER TABLE dbo.CauTraLoi ALTER COLUMN MaLoiMoi int NULL;
END;
GO



-- >>> Customer-scoped voucher schema
IF COL_LENGTH(N'dbo.Voucher', N'AudienceType') IS NULL
BEGIN
    ALTER TABLE dbo.Voucher
        ADD AudienceType nvarchar(10) NOT NULL
            CONSTRAINT DF_Voucher_AudienceType DEFAULT N'all';
END;
GO

IF COL_LENGTH(N'dbo.Voucher', N'AudienceTier') IS NULL
BEGIN
    ALTER TABLE dbo.Voucher
        ADD AudienceTier nvarchar(20) NULL;
END;
GO

IF OBJECT_ID(N'dbo.VoucherCustomer', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.VoucherCustomer
    (
        MaVoucher int NOT NULL,
        MaKH int NOT NULL,
        IsUsed bit NOT NULL CONSTRAINT DF_VoucherCustomer_IsUsed DEFAULT 0,
        UsedAt datetime2(7) NULL,
        CONSTRAINT PK_VoucherCustomer PRIMARY KEY (MaVoucher, MaKH),
        CONSTRAINT FK_VoucherCustomer_Voucher
            FOREIGN KEY (MaVoucher) REFERENCES dbo.Voucher(MaVoucher) ON DELETE CASCADE,
        CONSTRAINT FK_VoucherCustomer_KhachHang
            FOREIGN KEY (MaKH) REFERENCES dbo.KhachHang(MaKH)
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.VoucherCustomer')
      AND name = N'IX_VoucherCustomer_MaKH'
)
BEGIN
    CREATE INDEX IX_VoucherCustomer_MaKH ON dbo.VoucherCustomer(MaKH);
END;
GO

IF OBJECT_ID(N'dbo.VoucherCustomer', N'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.VoucherCustomer (MaVoucher, MaKH, IsUsed)
    SELECT voucher.MaVoucher, voucher.MaKH, 0
    FROM dbo.Voucher voucher
    WHERE voucher.MaKH IS NOT NULL
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.VoucherCustomer assignment
          WHERE assignment.MaVoucher = voucher.MaVoucher
            AND assignment.MaKH = voucher.MaKH
      );

    ;WITH RedeemedCustomerVouchers AS
    (
        SELECT MaVoucher, MaKH, MAX(NgayTao) AS UsedAt
        FROM dbo.HoaDon
        WHERE MaVoucher IS NOT NULL AND MaKH IS NOT NULL
        GROUP BY MaVoucher, MaKH
    )
    UPDATE target
    SET IsUsed = 1,
        UsedAt = redeemed.UsedAt
    FROM dbo.VoucherCustomer target
    INNER JOIN RedeemedCustomerVouchers redeemed
        ON redeemed.MaVoucher = target.MaVoucher
        AND redeemed.MaKH = target.MaKH;

    ;WITH RedeemedCustomerVouchers AS
    (
        SELECT MaVoucher, MaKH, MAX(NgayTao) AS UsedAt
        FROM dbo.HoaDon
        WHERE MaVoucher IS NOT NULL AND MaKH IS NOT NULL
        GROUP BY MaVoucher, MaKH
    )
    INSERT INTO dbo.VoucherCustomer (MaVoucher, MaKH, IsUsed, UsedAt)
    SELECT redeemed.MaVoucher, redeemed.MaKH, 1, redeemed.UsedAt
    FROM RedeemedCustomerVouchers redeemed
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.VoucherCustomer target
        WHERE target.MaVoucher = redeemed.MaVoucher
          AND target.MaKH = redeemed.MaKH
    );

    UPDATE dbo.Voucher
    SET AudienceType = N'selected'
    WHERE MaKH IS NOT NULL AND AudienceType = N'all';
END;
GO



-- >>> Promotion demo data
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.ChuongTrinhKhuyenMai', N'U') IS NULL
    THROW 50001, N'Không tìm thấy bảng ChuongTrinhKhuyenMai. Hãy cập nhật schema khuyến mãi trước.', 1;

IF OBJECT_ID(N'dbo.KhuyenMaiSanPham', N'U') IS NULL
    THROW 50002, N'Không tìm thấy bảng KhuyenMaiSanPham. Hãy cập nhật schema khuyến mãi trước.', 1;

DECLARE @Today date = CONVERT(date, GETDATE());
DECLARE @Year int = YEAR(@Today);
DECLARE @PastYear int = @Year - 1;
DECLARE @NewYearEnd datetime2 = DATEADD(SECOND, -1, DATEADD(DAY, 1, CONVERT(datetime2, DATEFROMPARTS(@Year + 1, 1, 15))));
DECLARE @DecemberStart datetime2 = CONVERT(datetime2, DATEFROMPARTS(@Year, 12, 1));
DECLARE @DecemberEnd datetime2 = DATEADD(SECOND, -1, CONVERT(datetime2, DATEFROMPARTS(@Year + 1, 1, 1)));
DECLARE @SaturdayOffset int = (5 - (DATEDIFF(DAY, CONVERT(date, '19000101'), @Today) % 7) + 7) % 7;
DECLARE @WeekendStart datetime2 = DATEADD(HOUR, 8, DATEADD(DAY, @SaturdayOffset, CONVERT(datetime2, @Today)));
DECLARE @WeekendEnd datetime2 = DATEADD(MINUTE, 1439, DATEADD(DAY, 1, CONVERT(datetime2, DATEADD(DAY, @SaturdayOffset, @Today))));

DECLARE @RequiredProducts TABLE
(
    CampaignName nvarchar(150) NOT NULL,
    ProductName nvarchar(100) NOT NULL,
    DiscountType int NOT NULL,
    DiscountValue decimal(12, 2) NOT NULL,
    SortOrder int NOT NULL,
    PRIMARY KEY (CampaignName, ProductName)
);

INSERT INTO @RequiredProducts (CampaignName, ProductName, DiscountType, DiscountValue, SortOrder)
VALUES
    (N'HAPPY NEW YEAR', N'Latte Nguyên Bản', 2, 5000, 1),
    (N'HAPPY NEW YEAR', N'Lệ Chi Thanh Trà', 2, 5000, 2),
    (N'HAPPY NEW YEAR', N'Matcha Bắp Bắp', 2, 5000, 3),
    (N'Ưu đãi tháng 12', N'Phin Mê Đen', 1, 15, 1),
    (N'Ưu đãi tháng 12', N'Phin Mê Sữa', 1, 15, 2),
    (N'Ưu đãi tháng 12', N'Phin Mê Xỉu', 1, 15, 3),
    (N'Ưu đãi cuối tuần', N'Americano', 1, 20, 1),
    (N'Ưu đãi cuối tuần', N'Cold Brew Chanh', 1, 20, 2),
    (N'Ưu đãi cuối tuần', N'Trà Đào Hồng Đài', 1, 20, 3);

DECLARE @AdditionalProducts TABLE
(
    CampaignName nvarchar(150) NOT NULL,
    ProductName nvarchar(100) NOT NULL,
    DiscountType int NOT NULL,
    DiscountValue decimal(12, 2) NOT NULL,
    SortOrder int NOT NULL,
    PRIMARY KEY (CampaignName, ProductName)
);

INSERT INTO @AdditionalProducts (CampaignName, ProductName, DiscountType, DiscountValue, SortOrder)
VALUES
    (N'Black Friday', N'Americano', 1, 25, 1),
    (N'Black Friday', N'Phin Mê Đen', 1, 25, 2),
    (N'Black Friday', N'Phin Mê Sữa', 1, 25, 3),
    (N'Ngày Nhà giáo Việt Nam', N'Latte Nguyên Bản', 2, 5000, 1),
    (N'Ngày Nhà giáo Việt Nam', N'Matcha Bắp Bắp', 2, 5000, 2),
    (N'Mừng Quốc khánh', N'Cold Brew Chanh', 1, 10, 1),
    (N'Mừng Quốc khánh', N'Trà Đào Hồng Đài', 1, 10, 2),
    (N'Mừng Quốc khánh', N'Lệ Chi Thanh Trà', 1, 10, 3),
    (N'Ưu đãi bánh ngọt mùa thu', N'Bánh Chuối', 2, 10000, 1),
    (N'Ưu đãi bánh ngọt mùa thu', N'Crème Flan', 2, 5000, 2),
    (N'Ưu đãi bánh ngọt mùa thu', N'Bánh Phô Mai Chanh Dây', 2, 10000, 3),
    (N'Ưu đãi khách hàng thân thiết', N'Matcha Latte', 1, 15, 1),
    (N'Ưu đãi khách hàng thân thiết', N'Espresso Sữa Đá', 1, 15, 2),
    (N'Ưu đãi cuối năm', N'Phin Mê Xỉu', 1, 10, 1),
    (N'Ưu đãi cuối năm', N'Matcha Bắp Bắp', 1, 10, 2),
    (N'Ưu đãi cuối năm', N'Americano', 1, 10, 3),
    (N'Chào năm mới', N'Latte Nguyên Bản', 1, 20, 1),
    (N'Chào năm mới', N'Cold Brew Quýt', 1, 20, 2),
    (N'Chào năm mới', N'Bánh Phô Mai Tan Chảy', 1, 20, 3);

IF EXISTS
(
    SELECT 1
    FROM @RequiredProducts AS required
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.SanPham AS product
        WHERE LTRIM(RTRIM(product.TenSP)) = required.ProductName
          AND ISNULL(product.TrangThai, 1) = 1
    )
)
OR EXISTS
(
    SELECT 1
    FROM @AdditionalProducts AS required
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.SanPham AS product
        WHERE LTRIM(RTRIM(product.TenSP)) = required.ProductName
          AND ISNULL(product.TrangThai, 1) = 1
    )
)
    THROW 50003, N'Thiếu sản phẩm áp dụng hoặc sản phẩm đang ngừng bán. Hãy kiểm tra tên sản phẩm trong @RequiredProducts.', 1;

DECLARE @HappyNewYearId int;
DECLARE @DecemberId int;
DECLARE @WeekendId int;

BEGIN TRY
    BEGIN TRANSACTION;

    SELECT TOP (1) @HappyNewYearId = MaCTKM
    FROM dbo.ChuongTrinhKhuyenMai
    WHERE TenCTKM = N'HAPPY NEW YEAR'
    ORDER BY MaCTKM;

    IF @HappyNewYearId IS NULL
    BEGIN
        INSERT INTO dbo.ChuongTrinhKhuyenMai
        (
            TenCTKM, MoTa, NgayBatDau, NgayKetThuc, Status, DiscountType,
            DiscountValue, MaxDiscountAmount, MinOrderAmount, TrangThai,
            ApplicationScope, OrderDiscountValue, OrderMinOrderAmount
        )
        VALUES
        (
            N'HAPPY NEW YEAR', N'Giảm giá sản phẩm và ưu đãi thêm theo giá trị đơn hàng.',
            @Today, @NewYearEnd,
            N'active', N'fixed', 5000, NULL, 0, 1, N'product', 15000, 100000
        );
        SET @HappyNewYearId = CONVERT(int, SCOPE_IDENTITY());
    END
    ELSE
    BEGIN
        UPDATE dbo.ChuongTrinhKhuyenMai
        SET MoTa = N'Giảm giá sản phẩm và ưu đãi thêm theo giá trị đơn hàng.',
            NgayBatDau = @Today,
        NgayKetThuc = @NewYearEnd,
            Status = N'active',
            DiscountType = N'fixed',
            DiscountValue = 5000,
            MaxDiscountAmount = NULL,
            MinOrderAmount = 0,
            TrangThai = 1,
            ApplicationScope = N'product',
            OrderDiscountValue = 15000,
            OrderMinOrderAmount = 100000
        WHERE MaCTKM = @HappyNewYearId;
    END;

    SELECT TOP (1) @DecemberId = MaCTKM
    FROM dbo.ChuongTrinhKhuyenMai
    WHERE TenCTKM = N'Ưu đãi tháng 12'
    ORDER BY MaCTKM;

    IF @DecemberId IS NULL
    BEGIN
        INSERT INTO dbo.ChuongTrinhKhuyenMai
        (
            TenCTKM, MoTa, NgayBatDau, NgayKetThuc, Status, DiscountType,
            DiscountValue, MaxDiscountAmount, MinOrderAmount, TrangThai,
            ApplicationScope, OrderDiscountValue, OrderMinOrderAmount
        )
        VALUES
        (
            N'Ưu đãi tháng 12', N'Giảm 15% cho các món cà phê Phin trong tháng 12.',
            @DecemberStart, @DecemberEnd, N'active', N'percent', 15, 10000, 0, 1,
            N'product', NULL, NULL
        );
        SET @DecemberId = CONVERT(int, SCOPE_IDENTITY());
    END
    ELSE
    BEGIN
        UPDATE dbo.ChuongTrinhKhuyenMai
        SET MoTa = N'Giảm 15% cho các món cà phê Phin trong tháng 12.',
            NgayBatDau = @DecemberStart,
            NgayKetThuc = @DecemberEnd,
            Status = N'active',
            DiscountType = N'percent',
            DiscountValue = 15,
            MaxDiscountAmount = 10000,
            MinOrderAmount = 0,
            TrangThai = 1,
            ApplicationScope = N'product',
            OrderDiscountValue = NULL,
            OrderMinOrderAmount = NULL
        WHERE MaCTKM = @DecemberId;
    END;

    SELECT TOP (1) @WeekendId = MaCTKM
    FROM dbo.ChuongTrinhKhuyenMai
    WHERE TenCTKM = N'Ưu đãi cuối tuần'
    ORDER BY MaCTKM;

    IF @WeekendId IS NULL
    BEGIN
        INSERT INTO dbo.ChuongTrinhKhuyenMai
        (
            TenCTKM, MoTa, NgayBatDau, NgayKetThuc, Status, DiscountType,
            DiscountValue, MaxDiscountAmount, MinOrderAmount, TrangThai,
            ApplicationScope, OrderDiscountValue, OrderMinOrderAmount
        )
        VALUES
        (
            N'Ưu đãi cuối tuần', N'Giảm 20% cho một số món được chọn, tối đa 15.000 đ mỗi món.',
            @WeekendStart, @WeekendEnd, N'active', N'percent', 20, 15000, 0, 1,
            N'product', NULL, NULL
        );
        SET @WeekendId = CONVERT(int, SCOPE_IDENTITY());
    END
    ELSE
    BEGIN
        UPDATE dbo.ChuongTrinhKhuyenMai
        SET MoTa = N'Giảm 20% cho một số món được chọn, tối đa 15.000 đ mỗi món.',
            NgayBatDau = @WeekendStart,
            NgayKetThuc = @WeekendEnd,
            Status = N'active',
            DiscountType = N'percent',
            DiscountValue = 20,
            MaxDiscountAmount = 15000,
            MinOrderAmount = 0,
            TrangThai = 1,
            ApplicationScope = N'product',
            OrderDiscountValue = NULL,
            OrderMinOrderAmount = NULL
        WHERE MaCTKM = @WeekendId;
    END;

    DECLARE @CampaignProducts TABLE
    (
        MaCTKM int NOT NULL,
        MaSP int NOT NULL,
        DiscountType int NOT NULL,
        DiscountValue decimal(12, 2) NOT NULL,
        SortOrder int NOT NULL,
        PRIMARY KEY (MaCTKM, MaSP)
    );

    INSERT INTO @CampaignProducts (MaCTKM, MaSP, DiscountType, DiscountValue, SortOrder)
    SELECT
        CASE required.CampaignName
            WHEN N'HAPPY NEW YEAR' THEN @HappyNewYearId
            WHEN N'Ưu đãi tháng 12' THEN @DecemberId
            ELSE @WeekendId
        END,
        product.MaSP,
        required.DiscountType,
        required.DiscountValue,
        required.SortOrder
    FROM @RequiredProducts AS required
    INNER JOIN dbo.SanPham AS product
        ON LTRIM(RTRIM(product.TenSP)) = required.ProductName
       AND ISNULL(product.TrangThai, 1) = 1;

    UPDATE promotionProduct
    SET TrangThai = 0
    FROM dbo.KhuyenMaiSanPham AS promotionProduct
    WHERE promotionProduct.MaCTKM IN (@HappyNewYearId, @DecemberId, @WeekendId)
      AND promotionProduct.MaVoucher IS NULL
      AND NOT EXISTS
      (
          SELECT 1
          FROM @CampaignProducts AS desired
          WHERE desired.MaCTKM = promotionProduct.MaCTKM
            AND desired.MaSP = promotionProduct.MaSP
      );

    UPDATE promotionProduct
    SET LoaiGiamGia = desired.DiscountType,
        GiaTriGiam = desired.DiscountValue,
        ShowOnStorefront = 1,
        SortOrder = desired.SortOrder,
        TrangThai = 1
    FROM dbo.KhuyenMaiSanPham AS promotionProduct
    INNER JOIN @CampaignProducts AS desired
        ON desired.MaCTKM = promotionProduct.MaCTKM
       AND desired.MaSP = promotionProduct.MaSP
    WHERE promotionProduct.MaVoucher IS NULL;

    INSERT INTO dbo.KhuyenMaiSanPham
    (
        MaCTKM, MaVoucher, MaSP, LoaiGiamGia, GiaTriGiam,
        ShowOnStorefront, SortOrder, TrangThai
    )
    SELECT
        desired.MaCTKM, NULL, desired.MaSP, desired.DiscountType,
        desired.DiscountValue, 1, desired.SortOrder, 1
    FROM @CampaignProducts AS desired
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.KhuyenMaiSanPham AS existing
        WHERE existing.MaCTKM = desired.MaCTKM
          AND existing.MaSP = desired.MaSP
          AND existing.MaVoucher IS NULL
    );

    DECLARE @AdditionalPrograms TABLE
    (
        ProgramName nvarchar(150) NOT NULL PRIMARY KEY,
        Description nvarchar(500) NOT NULL,
        StartsAt datetime2 NOT NULL,
        EndsAt datetime2 NOT NULL,
        Status nvarchar(20) NOT NULL,
        IsEnabled bit NOT NULL,
        DiscountType nvarchar(30) NOT NULL,
        DiscountValue decimal(12, 2) NOT NULL,
        MaxDiscountAmount decimal(12, 2) NULL,
        OrderDiscountValue decimal(12, 2) NULL,
        OrderMinOrderAmount decimal(12, 2) NULL
    );

    INSERT INTO @AdditionalPrograms
    (
        ProgramName, Description, StartsAt, EndsAt, Status, IsEnabled,
        DiscountType, DiscountValue, MaxDiscountAmount,
        OrderDiscountValue, OrderMinOrderAmount
    )
    VALUES
    (
        N'Black Friday', N'Chương trình Black Friday đã kết thúc; giảm 25% một số món, tối đa 20.000 đ.',
        CONVERT(datetime2, DATEFROMPARTS(@PastYear, 11, 20)),
        DATEADD(SECOND, -1, CONVERT(datetime2, DATEFROMPARTS(@PastYear, 12, 1))),
        N'active', 1, N'percent', 25, 20000, NULL, NULL
    ),
    (
        N'Ngày Nhà giáo Việt Nam', N'Ưu đãi 5.000 đ cho một số món nhân dịp 20/11; chương trình đã kết thúc.',
        CONVERT(datetime2, DATEFROMPARTS(@PastYear, 11, 17)),
        DATEADD(SECOND, -1, CONVERT(datetime2, DATEFROMPARTS(@PastYear, 11, 21))),
        N'active', 1, N'fixed', 5000, NULL, NULL, NULL
    ),
    (
        N'Mừng Quốc khánh', N'Chương trình Quốc khánh đã kết thúc; giảm 10% một số món, tối đa 10.000 đ.',
        CONVERT(datetime2, DATEFROMPARTS(@PastYear, 9, 1)),
        DATEADD(SECOND, -1, CONVERT(datetime2, DATEFROMPARTS(@PastYear, 9, 4))),
        N'active', 1, N'percent', 10, 10000, NULL, NULL
    ),
    (
        N'Ưu đãi bánh ngọt mùa thu', N'Chương trình mùa thu đã kết thúc; giảm trực tiếp cho một số loại bánh.',
        CONVERT(datetime2, DATEFROMPARTS(@PastYear, 10, 1)),
        DATEADD(SECOND, -1, CONVERT(datetime2, DATEFROMPARTS(@PastYear, 11, 1))),
        N'active', 1, N'fixed', 10000, NULL, NULL, NULL
    ),
    (
        N'Ưu đãi khách hàng thân thiết', N'Ưu đãi dành cho khách hàng thân thiết; hiện đang tạm ngưng.',
        CONVERT(datetime2, @Today),
        DATEADD(SECOND, -1, DATEADD(DAY, 31, CONVERT(datetime2, @Today))),
        N'paused', 0, N'percent', 15, 15000, 20000, 150000
    ),
    (
        N'Ưu đãi cuối năm', N'Giảm 10% một số món và giảm thêm theo giá trị hóa đơn trong tháng 12.',
        CONVERT(datetime2, @Today),
        @DecemberEnd,
        N'active', 1, N'percent', 10, 10000, 10000, 100000
    ),
    (
        N'Chào năm mới', N'Chương trình sắp diễn ra; giảm 20% một số món và ưu đãi thêm cho đơn đủ điều kiện.',
        DATEADD(DAY, 15, CONVERT(datetime2, @Today)),
        DATEADD(SECOND, -1, DATEADD(DAY, 26, CONVERT(datetime2, @Today))),
        N'active', 1, N'percent', 20, 20000, 15000, 120000
    );

    UPDATE program
    SET MoTa = seed.Description,
        NgayBatDau = seed.StartsAt,
        NgayKetThuc = seed.EndsAt,
        Status = seed.Status,
        TrangThai = seed.IsEnabled,
        DiscountType = seed.DiscountType,
        DiscountValue = seed.DiscountValue,
        MaxDiscountAmount = seed.MaxDiscountAmount,
        MinOrderAmount = 0,
        ApplicationScope = N'product',
        OrderDiscountValue = seed.OrderDiscountValue,
        OrderMinOrderAmount = seed.OrderMinOrderAmount
    FROM dbo.ChuongTrinhKhuyenMai AS program
    INNER JOIN @AdditionalPrograms AS seed ON seed.ProgramName = program.TenCTKM;

    INSERT INTO dbo.ChuongTrinhKhuyenMai
    (
        TenCTKM, MoTa, NgayBatDau, NgayKetThuc, Status, TrangThai,
        DiscountType, DiscountValue, MaxDiscountAmount, MinOrderAmount,
        ApplicationScope, OrderDiscountValue, OrderMinOrderAmount
    )
    SELECT
        seed.ProgramName, seed.Description, seed.StartsAt, seed.EndsAt,
        seed.Status, seed.IsEnabled, seed.DiscountType, seed.DiscountValue,
        seed.MaxDiscountAmount, 0, N'product',
        seed.OrderDiscountValue, seed.OrderMinOrderAmount
    FROM @AdditionalPrograms AS seed
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.ChuongTrinhKhuyenMai AS existing
        WHERE existing.TenCTKM = seed.ProgramName
    );

    DECLARE @AdditionalProgramIds TABLE
    (
        ProgramName nvarchar(150) NOT NULL PRIMARY KEY,
        MaCTKM int NOT NULL,
        IsEnabled bit NOT NULL
    );

    INSERT INTO @AdditionalProgramIds (ProgramName, MaCTKM, IsEnabled)
    SELECT seed.ProgramName, program.MaCTKM, seed.IsEnabled
    FROM @AdditionalPrograms AS seed
    INNER JOIN dbo.ChuongTrinhKhuyenMai AS program ON program.TenCTKM = seed.ProgramName;

    DECLARE @AdditionalCampaignProducts TABLE
    (
        MaCTKM int NOT NULL,
        MaSP int NOT NULL,
        DiscountType int NOT NULL,
        DiscountValue decimal(12, 2) NOT NULL,
        SortOrder int NOT NULL,
        IsEnabled bit NOT NULL,
        PRIMARY KEY (MaCTKM, MaSP)
    );

    INSERT INTO @AdditionalCampaignProducts
    (
        MaCTKM, MaSP, DiscountType, DiscountValue, SortOrder, IsEnabled
    )
    SELECT
        program.MaCTKM, product.MaSP, required.DiscountType,
        required.DiscountValue, required.SortOrder, program.IsEnabled
    FROM @AdditionalProducts AS required
    INNER JOIN @AdditionalProgramIds AS program ON program.ProgramName = required.CampaignName
    INNER JOIN dbo.SanPham AS product
        ON LTRIM(RTRIM(product.TenSP)) = required.ProductName
       AND ISNULL(product.TrangThai, 1) = 1;

    UPDATE promotionProduct
    SET TrangThai = 0
    FROM dbo.KhuyenMaiSanPham AS promotionProduct
    WHERE promotionProduct.MaCTKM IN (SELECT MaCTKM FROM @AdditionalProgramIds)
      AND promotionProduct.MaVoucher IS NULL
      AND NOT EXISTS
      (
          SELECT 1
          FROM @AdditionalCampaignProducts AS desired
          WHERE desired.MaCTKM = promotionProduct.MaCTKM
            AND desired.MaSP = promotionProduct.MaSP
      );

    UPDATE promotionProduct
    SET LoaiGiamGia = desired.DiscountType,
        GiaTriGiam = desired.DiscountValue,
        ShowOnStorefront = 1,
        SortOrder = desired.SortOrder,
        TrangThai = desired.IsEnabled
    FROM dbo.KhuyenMaiSanPham AS promotionProduct
    INNER JOIN @AdditionalCampaignProducts AS desired
        ON desired.MaCTKM = promotionProduct.MaCTKM
       AND desired.MaSP = promotionProduct.MaSP
    WHERE promotionProduct.MaVoucher IS NULL;

    INSERT INTO dbo.KhuyenMaiSanPham
    (
        MaCTKM, MaVoucher, MaSP, LoaiGiamGia, GiaTriGiam,
        ShowOnStorefront, SortOrder, TrangThai
    )
    SELECT
        desired.MaCTKM, NULL, desired.MaSP, desired.DiscountType,
        desired.DiscountValue, 1, desired.SortOrder, desired.IsEnabled
    FROM @AdditionalCampaignProducts AS desired
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.KhuyenMaiSanPham AS existing
        WHERE existing.MaCTKM = desired.MaCTKM
          AND existing.MaSP = desired.MaSP
          AND existing.MaVoucher IS NULL
    );

    COMMIT TRANSACTION;

    SELECT
        program.MaCTKM,
        program.TenCTKM,
        program.Status,
        program.NgayBatDau,
        program.NgayKetThuc,
        program.DiscountType,
        program.DiscountValue,
        program.MaxDiscountAmount,
        program.OrderMinOrderAmount,
        program.OrderDiscountValue,
        COUNT(promotionProduct.MaKMSP) AS SoSanPhamDaGan
    FROM dbo.ChuongTrinhKhuyenMai AS program
    LEFT JOIN dbo.KhuyenMaiSanPham AS promotionProduct
        ON promotionProduct.MaCTKM = program.MaCTKM
       AND promotionProduct.MaVoucher IS NULL
    WHERE program.MaCTKM IN (@HappyNewYearId, @DecemberId, @WeekendId)
       OR program.MaCTKM IN (SELECT MaCTKM FROM @AdditionalProgramIds)
    GROUP BY
        program.MaCTKM, program.TenCTKM, program.Status,
        program.NgayBatDau, program.NgayKetThuc, program.DiscountType,
        program.DiscountValue, program.MaxDiscountAmount,
        program.OrderMinOrderAmount, program.OrderDiscountValue
    ORDER BY program.MaCTKM;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

-- >>> Statistics demo orders and purchases
IF NOT EXISTS (SELECT 1 FROM dbo.NguyenLieu WHERE TenNL = N'Hạt cà phê')
    INSERT INTO dbo.NguyenLieu (TenNL, DonViTinh, GiaVon)
    VALUES (N'Hạt cà phê', N'kg', 180000);

IF NOT EXISTS (SELECT 1 FROM dbo.NguyenLieu WHERE TenNL = N'Sữa tươi')
    INSERT INTO dbo.NguyenLieu (TenNL, DonViTinh, GiaVon)
    VALUES (N'Sữa tươi', N'lít', 32000);

IF NOT EXISTS (SELECT 1 FROM dbo.NguyenLieu WHERE TenNL = N'Bột matcha')
    INSERT INTO dbo.NguyenLieu (TenNL, DonViTinh, GiaVon)
    VALUES (N'Bột matcha', N'kg', 420000);

IF NOT EXISTS (SELECT 1 FROM dbo.NguyenLieu WHERE TenNL = N'Trà đào')
    INSERT INTO dbo.NguyenLieu (TenNL, DonViTinh, GiaVon)
    VALUES (N'Trà đào', N'kg', 95000);
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ReportYear int = 2026;
DECLARE @OrderMarker nvarchar(255) = N'DEMO-STAT-2026-ORDER';
DECLARE @OrderMarkerPattern nvarchar(255) = @OrderMarker + N'-%';
DECLARE @PurchaseMarker nvarchar(255) = N'DEMO-STAT-2026-PURCHASE';
DECLARE @StaffId int;
DECLARE @SupplierId int;
DECLARE @ProductCount int;

IF EXISTS (SELECT 1 FROM dbo.HoaDon WHERE GhiChu LIKE @OrderMarkerPattern)
   OR EXISTS (SELECT 1 FROM dbo.PhieuNhap WHERE GhiChu = @PurchaseMarker)
BEGIN
    PRINT N'Dữ liệu thống kê mẫu năm 2026 đã tồn tại; không thêm trùng.';
    RETURN;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.NhanVien)
    THROW 50001, N'Cần có ít nhất một nhân viên trước khi chạy script.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.NhaCungCap WHERE ISNULL(TrangThai, 1) = 1)
    THROW 50002, N'Cần có ít nhất một nhà cung cấp đang hoạt động trước khi chạy script.', 1;

SELECT TOP (1) @StaffId = MaNV
FROM dbo.NhanVien
ORDER BY MaNV;

SELECT TOP (1) @SupplierId = MaNCC
FROM dbo.NhaCungCap
WHERE ISNULL(TrangThai, 1) = 1
ORDER BY MaNCC;

DECLARE @Products TABLE
(
    RowNo int NOT NULL PRIMARY KEY,
    MaSP int NOT NULL,
    MaBienThe int NOT NULL,
    GiaBan decimal(12, 2) NOT NULL
);

;WITH ActiveVariants AS
(
    SELECT
        p.MaSP,
        v.MaBienThe,
        v.GiaBan,
        ROW_NUMBER() OVER (PARTITION BY p.MaSP ORDER BY v.MaBienThe) AS VariantNo
    FROM dbo.SanPham AS p
    INNER JOIN dbo.BienTheSanPham AS v ON v.MaSP = p.MaSP
    WHERE ISNULL(p.TrangThai, 1) = 1
      AND ISNULL(v.TrangThai, 1) = 1
)
INSERT INTO @Products (RowNo, MaSP, MaBienThe, GiaBan)
SELECT TOP (6)
    ROW_NUMBER() OVER (ORDER BY MaSP),
    MaSP,
    MaBienThe,
    GiaBan
FROM ActiveVariants
WHERE VariantNo = 1
ORDER BY MaSP;

SELECT @ProductCount = COUNT(*) FROM @Products;

IF @ProductCount < 4
    THROW 50003, N'Cần ít nhất 4 sản phẩm đang bán có biến thể hoạt động.', 1;

DECLARE @PurchaseItems TABLE
(
    RowNo int NOT NULL PRIMARY KEY,
    MaNL int NULL,
    MaSP int NULL,
    DonGia decimal(12, 2) NOT NULL
);

;WITH RankedIngredients AS
(
    SELECT
        MaNL,
        COALESCE(NULLIF(GiaVon, 0), 15000) AS DonGia,
        ROW_NUMBER() OVER (ORDER BY MaNL) AS RowNo
    FROM dbo.NguyenLieu
)
INSERT INTO @PurchaseItems (RowNo, MaNL, MaSP, DonGia)
SELECT RowNo, MaNL, NULL, DonGia
FROM RankedIngredients
WHERE RowNo <= 3;

IF NOT EXISTS (SELECT 1 FROM @PurchaseItems)
BEGIN
    INSERT INTO @PurchaseItems (RowNo, MaNL, MaSP, DonGia)
    SELECT RowNo, NULL, MaSP, ROUND(GiaBan * 0.4, 2)
    FROM @Products
    WHERE RowNo <= 3;
END;

DECLARE @SalesOrders TABLE
(
    OrderNo int IDENTITY(1, 1) PRIMARY KEY,
    MonthNo int NOT NULL,
    CycleNo int NOT NULL,
    OrderDate date NOT NULL
);

INSERT INTO @SalesOrders (MonthNo, CycleNo, OrderDate)
SELECT months.MonthNo, cycles.CycleNo,
       DATEFROMPARTS(@ReportYear, months.MonthNo, 5 + ((cycles.CycleNo - 1) * 7))
FROM (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12)) AS months(MonthNo)
CROSS JOIN (VALUES (1),(2),(3),(4)) AS cycles(CycleNo)
WHERE DATEFROMPARTS(@ReportYear, months.MonthNo, 5 + ((cycles.CycleNo - 1) * 7))
      <= CONVERT(date, GETDATE());

DECLARE @SalesLines TABLE
(
    OrderNo int NOT NULL,
    MaSP int NOT NULL,
    MaBienThe int NOT NULL,
    SoLuong int NOT NULL,
    GiaBan decimal(12, 2) NOT NULL,
    ThanhTien decimal(12, 2) NOT NULL
);

INSERT INTO @SalesLines (OrderNo, MaSP, MaBienThe, SoLuong, GiaBan, ThanhTien)
SELECT
    orders.OrderNo,
    product.MaSP,
    product.MaBienThe,
    quantity.SoLuong,
    product.GiaBan,
    CONVERT(decimal(12, 2), quantity.SoLuong * product.GiaBan)
FROM @SalesOrders AS orders
CROSS JOIN (VALUES (1),(2),(3),(4)) AS lineItems(ItemNo)
INNER JOIN @Products AS product
    ON product.RowNo = ((orders.OrderNo + lineItems.ItemNo - 2) % @ProductCount) + 1
CROSS APPLY
(
    SELECT 3 + ((orders.MonthNo + orders.CycleNo + lineItems.ItemNo) % 4) AS SoLuong
) AS quantity;

DECLARE @OrderTotals TABLE
(
    OrderNo int NOT NULL PRIMARY KEY,
    NgayTao datetime2 NOT NULL,
    TongTien decimal(12, 2) NOT NULL
);

INSERT INTO @OrderTotals (OrderNo, NgayTao, TongTien)
SELECT
    orders.OrderNo,
    DATEADD(MINUTE, 540 + (orders.CycleNo * 90), CONVERT(datetime2, orders.OrderDate)),
    SUM(lines.ThanhTien)
FROM @SalesOrders AS orders
INNER JOIN @SalesLines AS lines ON lines.OrderNo = orders.OrderNo
GROUP BY orders.OrderNo, orders.OrderDate, orders.CycleNo;

DECLARE @InsertedOrders TABLE
(
    MaHD int NOT NULL,
    OrderNo int NOT NULL
);

DECLARE @PurchaseOrders TABLE
(
    MonthNo int NOT NULL PRIMARY KEY,
    NgayNhap datetime2 NOT NULL
);

INSERT INTO @PurchaseOrders (MonthNo, NgayNhap)
SELECT months.MonthNo,
       DATEADD(HOUR, 9, CONVERT(datetime2, DATEFROMPARTS(@ReportYear, months.MonthNo, 3)))
FROM (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12)) AS months(MonthNo)
WHERE DATEFROMPARTS(@ReportYear, months.MonthNo, 3) <= CONVERT(date, GETDATE());

DECLARE @PurchaseLines TABLE
(
    MonthNo int NOT NULL,
    RowNo int NOT NULL,
    MaNL int NULL,
    MaSP int NULL,
    SoLuong decimal(10, 2) NOT NULL,
    DonGia decimal(12, 2) NOT NULL,
    ThanhTien decimal(12, 2) NOT NULL,
    PRIMARY KEY (MonthNo, RowNo)
);

INSERT INTO @PurchaseLines (MonthNo, RowNo, MaNL, MaSP, SoLuong, DonGia, ThanhTien)
SELECT
    orders.MonthNo,
    item.RowNo,
    item.MaNL,
    item.MaSP,
    quantity.SoLuong,
    item.DonGia,
    CONVERT(decimal(12, 2), quantity.SoLuong * item.DonGia)
FROM @PurchaseOrders AS orders
CROSS JOIN @PurchaseItems AS item
CROSS APPLY
(
    SELECT CONVERT(decimal(10, 2), 18 + ((orders.MonthNo + item.RowNo * 3) % 13)) AS SoLuong
) AS quantity;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.HoaDon
    (
        MaKH, MaNV, LoaiDonHang, TongTien, TienGiamGia, TrangThai, NgayTao,
        PhiGiao, HoTenNguoiNhan, SdtNguoiNhan, GhiChu, TamTinh, PhuongThucThanhToan
    )
    SELECT
        NULL,
        @StaffId,
        N'Tại quán',
        source.TongTien,
        0,
        N'Hoàn thành',
        source.NgayTao,
        0,
        N'Khách tại quán',
        N'0900000000',
        CONCAT(@OrderMarker, N'-', RIGHT('000' + CONVERT(varchar(10), source.OrderNo), 3)),
        CONVERT(int, ROUND(source.TongTien, 0)),
        CASE source.OrderNo % 3
            WHEN 0 THEN N'Tiền mặt'
            WHEN 1 THEN N'Chuyển khoản'
            ELSE N'Ví điện tử'
        END
    FROM @OrderTotals AS source;

    INSERT INTO @InsertedOrders (MaHD, OrderNo)
    SELECT orderRow.MaHD, source.OrderNo
    FROM @OrderTotals AS source
    INNER JOIN dbo.HoaDon AS orderRow
        ON orderRow.GhiChu = CONCAT(@OrderMarker, N'-', RIGHT('000' + CONVERT(varchar(10), source.OrderNo), 3));

    INSERT INTO dbo.ChiTietHoaDon
    (
        MaHD, MaSP, MaBienThe, SoLuong, GiaBan, ThanhTien, TienTopping
    )
    SELECT
        inserted.MaHD,
        lines.MaSP,
        lines.MaBienThe,
        lines.SoLuong,
        lines.GiaBan,
        lines.ThanhTien,
        0
    FROM @SalesLines AS lines
    INNER JOIN @InsertedOrders AS inserted ON inserted.OrderNo = lines.OrderNo;

    IF COL_LENGTH(N'dbo.ChiTietHoaDon', N'OriginalPrice') IS NOT NULL
       AND COL_LENGTH(N'dbo.ChiTietHoaDon', N'DiscountAmount') IS NOT NULL
       AND COL_LENGTH(N'dbo.ChiTietHoaDon', N'FinalPrice') IS NOT NULL
    BEGIN
        EXEC sys.sp_executesql
            N'UPDATE detail
              SET OriginalPrice = detail.GiaBan * detail.SoLuong,
                  DiscountAmount = 0,
                  FinalPrice = detail.ThanhTien
              FROM dbo.ChiTietHoaDon AS detail
              INNER JOIN dbo.HoaDon AS header ON header.MaHD = detail.MaHD
              WHERE header.GhiChu LIKE @Marker;',
            N'@Marker nvarchar(255)',
            @Marker = @OrderMarkerPattern;
    END;

    DECLARE @InsertedPurchases TABLE
    (
        MaPN int NOT NULL,
        MonthNo int NOT NULL
    );

    INSERT INTO dbo.PhieuNhap
    (
        MaNCC, MaNV, NgayNhap, TongTien, GhiChu, TrangThai,
        NguoiLap, NguoiDuyet, NgayDuyet
    )
    SELECT
        @SupplierId,
        @StaffId,
        source.NgayNhap,
        totals.TongTien,
        @PurchaseMarker,
        N'Đã duyệt',
        N'Nhân viên',
        N'Quản lý',
        source.NgayNhap
    FROM @PurchaseOrders AS source
    INNER JOIN
    (
        SELECT MonthNo, SUM(ThanhTien) AS TongTien
        FROM @PurchaseLines
        GROUP BY MonthNo
    ) AS totals ON totals.MonthNo = source.MonthNo;

    INSERT INTO @InsertedPurchases (MaPN, MonthNo)
    SELECT purchase.MaPN, source.MonthNo
    FROM @PurchaseOrders AS source
    INNER JOIN dbo.PhieuNhap AS purchase
        ON purchase.NgayNhap = source.NgayNhap
       AND purchase.GhiChu = @PurchaseMarker;

    INSERT INTO dbo.ChiTietPhieuNhap (MaPN, MaNL, MaSP, SoLuong, DonGia, ThanhTien)
    SELECT
        inserted.MaPN,
        lines.MaNL,
        lines.MaSP,
        lines.SoLuong,
        lines.DonGia,
        lines.ThanhTien
    FROM @PurchaseLines AS lines
    INNER JOIN @InsertedPurchases AS inserted ON inserted.MonthNo = lines.MonthNo;

    COMMIT TRANSACTION;

    SELECT
        N'Hóa đơn mẫu đã thêm' AS LoaiDuLieu,
        COUNT(*) AS SoLuong,
        SUM(TongTien) AS TongTien
    FROM dbo.HoaDon
    WHERE GhiChu LIKE @OrderMarkerPattern
    UNION ALL
    SELECT
        N'Phiếu nhập mẫu đã thêm',
        COUNT(*),
        SUM(TongTien)
    FROM dbo.PhieuNhap
    WHERE GhiChu = @PurchaseMarker;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO

-- >>> Order status history schema and initial history
USE CoffeeShopDB;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.LichSuTrangThaiHoaDon', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LichSuTrangThaiHoaDon
    (
        MaLichSu int IDENTITY(1,1) NOT NULL,
        MaHD int NOT NULL,
        TrangThai nvarchar(50) NOT NULL,
        ThoiGian datetime2 NOT NULL,
        NguoiXuLy nvarchar(100) NULL,
        CONSTRAINT PK_LichSuTrangThaiHoaDon PRIMARY KEY (MaLichSu),
        CONSTRAINT FK_LichSuTrangThaiHoaDon_HoaDon_MaHD
            FOREIGN KEY (MaHD) REFERENCES dbo.HoaDon(MaHD) ON DELETE CASCADE
    );
END;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.LichSuTrangThaiHoaDon')
      AND name = N'IX_LichSuTrangThaiHoaDon_MaHD'
)
BEGIN
    CREATE INDEX IX_LichSuTrangThaiHoaDon_MaHD
        ON dbo.LichSuTrangThaiHoaDon(MaHD);
END;

INSERT INTO dbo.LichSuTrangThaiHoaDon (MaHD, TrangThai, ThoiGian, NguoiXuLy)
SELECT orderHeader.MaHD,
       orderHeader.TrangThai,
       COALESCE(orderHeader.NgayCapNhat, orderHeader.NgayTao),
       orderHeader.NguoiXuLy
FROM dbo.HoaDon AS orderHeader
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.LichSuTrangThaiHoaDon AS statusHistory
    WHERE statusHistory.MaHD = orderHeader.MaHD
);

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
BEGIN
    EXEC sys.sp_executesql N'
        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.__EFMigrationsHistory
            WHERE MigrationId = N''20261203111500_AddOrderStatusHistory''
        )
        BEGIN
            INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
            VALUES (N''20261203111500_AddOrderStatusHistory'', N''8.0.0'');
        END;';
END;

COMMIT TRANSACTION;
GO

-- Representative CRM, survey, voucher and contact data for a fresh demo database.
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Voucher
        WHERE MaCode = N'WELCOME10'
    )
    BEGIN
        INSERT INTO dbo.Voucher
        (
            MaKH, MaCTKM, LoaiGiamGia, MaCode, PhanLoaiGiam, GiaTriGiam,
            TrangThai, DonToiThieu, TenChuongTrinh, GiamToiDa,
            SoLuongToiDa, SoLuongDaDung, NgayBatDau, NgayKetThuc,
            UsageType, IsRedeemableByPoints, PointsCost, AudienceType, AudienceTier
        )
        VALUES
        (
            1, NULL, 1, N'WELCOME10', N'PERCENT', 10,
            1, 50000, N'Ưu đãi khách hàng được chọn', 20000,
            100, 0, DATEADD(DAY, -1, GETDATE()), DATEADD(YEAR, 1, GETDATE()),
            N'multi', 0, 0, N'selected', NULL
        );
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.VoucherCustomer
        WHERE MaVoucher = (SELECT MaVoucher FROM dbo.Voucher WHERE MaCode = N'WELCOME10')
          AND MaKH = 1
    )
    BEGIN
        INSERT INTO dbo.VoucherCustomer (MaVoucher, MaKH, IsUsed)
        SELECT MaVoucher, 1, 0
        FROM dbo.Voucher
        WHERE MaCode = N'WELCOME10';
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Voucher WHERE MaCode = N'COFFEE15K')
    BEGIN
        INSERT INTO dbo.Voucher
        (
            MaKH, MaCTKM, LoaiGiamGia, MaCode, PhanLoaiGiam, GiaTriGiam,
            TrangThai, DonToiThieu, TenChuongTrinh, GiamToiDa,
            SoLuongToiDa, SoLuongDaDung, NgayBatDau, NgayKetThuc,
            UsageType, IsRedeemableByPoints, PointsCost, AudienceType, AudienceTier
        )
        VALUES
        (
            NULL, NULL, 2, N'COFFEE15K', N'AMOUNT', 15000,
            1, 80000, N'Ưu đãi dùng thử', 15000,
            200, 0, DATEADD(DAY, -1, GETDATE()), DATEADD(YEAR, 1, GETDATE()),
            N'multi', 0, 0, N'all', NULL
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Voucher WHERE MaCode = N'DONGMEMBER')
    BEGIN
        INSERT INTO dbo.Voucher
        (
            MaKH, MaCTKM, LoaiGiamGia, MaCode, PhanLoaiGiam, GiaTriGiam,
            TrangThai, DonToiThieu, TenChuongTrinh, GiamToiDa,
            SoLuongToiDa, SoLuongDaDung, NgayBatDau, NgayKetThuc,
            UsageType, IsRedeemableByPoints, PointsCost, AudienceType, AudienceTier
        )
        VALUES
        (
            NULL, NULL, 2, N'DONGMEMBER', N'AMOUNT', 10000,
            1, 50000, N'Ưu đãi thành viên hạng Đồng', 10000,
            100, 0, DATEADD(DAY, -1, GETDATE()), DATEADD(YEAR, 1, GETDATE()),
            N'multi', 0, 0, N'tier', N'Đồng'
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Voucher WHERE MaCode = N'DIEM100')
    BEGIN
        INSERT INTO dbo.Voucher
        (
            MaKH, MaCTKM, LoaiGiamGia, MaCode, PhanLoaiGiam, GiaTriGiam,
            TrangThai, DonToiThieu, TenChuongTrinh, GiamToiDa,
            SoLuongToiDa, SoLuongDaDung, NgayBatDau, NgayKetThuc,
            UsageType, IsRedeemableByPoints, PointsCost, AudienceType, AudienceTier
        )
        VALUES
        (
            NULL, NULL, 2, N'DIEM100', N'AMOUNT', 20000,
            1, 0, N'Đổi điểm thưởng (100 điểm)', 20000,
            100, 0, DATEADD(DAY, -1, GETDATE()), DATEADD(YEAR, 1, GETDATE()),
            N'single', 1, 100, N'all', NULL
        );
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.LichSuDiem
        WHERE MaKH = 1 AND LyDo = N'Dữ liệu demo khởi tạo'
    )
    BEGIN
        INSERT INTO dbo.LichSuDiem (MaHD, MaKH, DiemThayDoi, LyDo, NgayThucHien)
        VALUES (2, 1, 200, N'Dữ liệu demo khởi tạo', DATEADD(DAY, -1, GETDATE()));

        UPDATE dbo.KhachHang
        SET DiemTichLuy = ISNULL(DiemTichLuy, 0) + 200
        WHERE MaKH = 1;
    END;

    DECLARE @DemoSurveyId int;
    DECLARE @RatingQuestionId int;
    DECLARE @ChoiceQuestionId int;
    DECLARE @CommentQuestionId int;
    DECLARE @SurveyResponseId int;
    DECLARE @AdminAccountId int;

    SELECT TOP (1) @AdminAccountId = MaTaiKhoan
    FROM dbo.TaiKhoan
    WHERE TenDangNhap = N'admin'
    ORDER BY MaTaiKhoan;

    SELECT TOP (1) @DemoSurveyId = MaKhaoSat
    FROM dbo.KhaoSat
    WHERE TieuDe = N'Khảo sát trải nghiệm khách hàng (Demo)'
    ORDER BY MaKhaoSat;

    IF @DemoSurveyId IS NULL
    BEGIN
        INSERT INTO dbo.KhaoSat
        (
            MaTaiKhoan, TieuDe, MoTa, NgayBatDau, NgayKetThuc, DoiTuong
        )
        VALUES
        (
            @AdminAccountId,
            N'Khảo sát trải nghiệm khách hàng (Demo)',
            N'Dữ liệu mẫu để kiểm tra câu hỏi, lựa chọn và thống kê phản hồi.',
            DATEADD(DAY, -30, GETDATE()),
            DATEADD(YEAR, 1, GETDATE()),
            N'TatCa'
        );
        SET @DemoSurveyId = CONVERT(int, SCOPE_IDENTITY());
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.CauHoiKhaoSat
        WHERE MaKhaoSat = @DemoSurveyId AND NoiDungCauHoi = N'Bạn đánh giá trải nghiệm chung thế nào?'
    )
        INSERT INTO dbo.CauHoiKhaoSat (MaKhaoSat, NoiDungCauHoi, LoaiCauHoi, ThuTu)
        VALUES (@DemoSurveyId, N'Bạn đánh giá trải nghiệm chung thế nào?', N'SAO', 1);

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.CauHoiKhaoSat
        WHERE MaKhaoSat = @DemoSurveyId AND NoiDungCauHoi = N'Bạn thường chọn loại đồ uống nào?'
    )
        INSERT INTO dbo.CauHoiKhaoSat (MaKhaoSat, NoiDungCauHoi, LoaiCauHoi, ThuTu)
        VALUES (@DemoSurveyId, N'Bạn thường chọn loại đồ uống nào?', N'MOT_LUA_CHON', 2);

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.CauHoiKhaoSat
        WHERE MaKhaoSat = @DemoSurveyId AND NoiDungCauHoi = N'Bạn muốn quán cải thiện điều gì?'
    )
        INSERT INTO dbo.CauHoiKhaoSat (MaKhaoSat, NoiDungCauHoi, LoaiCauHoi, ThuTu)
        VALUES (@DemoSurveyId, N'Bạn muốn quán cải thiện điều gì?', N'TU_LUAN', 3);

    SELECT @RatingQuestionId = MaCauHoi
    FROM dbo.CauHoiKhaoSat
    WHERE MaKhaoSat = @DemoSurveyId AND NoiDungCauHoi = N'Bạn đánh giá trải nghiệm chung thế nào?';

    SELECT @ChoiceQuestionId = MaCauHoi
    FROM dbo.CauHoiKhaoSat
    WHERE MaKhaoSat = @DemoSurveyId AND NoiDungCauHoi = N'Bạn thường chọn loại đồ uống nào?';

    SELECT @CommentQuestionId = MaCauHoi
    FROM dbo.CauHoiKhaoSat
    WHERE MaKhaoSat = @DemoSurveyId AND NoiDungCauHoi = N'Bạn muốn quán cải thiện điều gì?';

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.DapAnLuaChonKhaoSat
        WHERE MaCauHoi = @ChoiceQuestionId AND NoiDung = N'Cà phê'
    )
        INSERT INTO dbo.DapAnLuaChonKhaoSat (MaCauHoi, NoiDung, ThuTu)
        VALUES (@ChoiceQuestionId, N'Cà phê', 1);

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.DapAnLuaChonKhaoSat
        WHERE MaCauHoi = @ChoiceQuestionId AND NoiDung = N'Trà và đồ uống khác'
    )
        INSERT INTO dbo.DapAnLuaChonKhaoSat (MaCauHoi, NoiDung, ThuTu)
        VALUES (@ChoiceQuestionId, N'Trà và đồ uống khác', 2);

    SELECT @SurveyResponseId = MaLuotTraLoi
    FROM dbo.LuotThamGiaKhaoSat
    WHERE MaKhaoSat = @DemoSurveyId AND MaKH = 1;

    IF @SurveyResponseId IS NULL
    BEGIN
        INSERT INTO dbo.LuotThamGiaKhaoSat (MaKhaoSat, MaKH, NgayHoanThanh)
        VALUES (@DemoSurveyId, 1, DATEADD(DAY, -2, GETDATE()));
        SET @SurveyResponseId = CONVERT(int, SCOPE_IDENTITY());
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.CauTraLoi
        WHERE MaLuotTraLoi = @SurveyResponseId AND MaCauHoi = @RatingQuestionId
    )
        INSERT INTO dbo.CauTraLoi (MaLoiMoi, MaCauHoi, MaDanhMuc, NoiDungTraLoi, NgayTraLoi, MaLuotTraLoi)
        VALUES (NULL, @RatingQuestionId, NULL, N'5', DATEADD(DAY, -2, GETDATE()), @SurveyResponseId);

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.CauTraLoi
        WHERE MaLuotTraLoi = @SurveyResponseId AND MaCauHoi = @ChoiceQuestionId
    )
        INSERT INTO dbo.CauTraLoi (MaLoiMoi, MaCauHoi, MaDanhMuc, NoiDungTraLoi, NgayTraLoi, MaLuotTraLoi)
        VALUES (NULL, @ChoiceQuestionId, NULL, N'Cà phê', DATEADD(DAY, -2, GETDATE()), @SurveyResponseId);

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.CauTraLoi
        WHERE MaLuotTraLoi = @SurveyResponseId AND MaCauHoi = @CommentQuestionId
    )
        INSERT INTO dbo.CauTraLoi (MaLoiMoi, MaCauHoi, MaDanhMuc, NoiDungTraLoi, NgayTraLoi, MaLuotTraLoi)
        VALUES (NULL, @CommentQuestionId, NULL, N'Mong quán bổ sung thêm lựa chọn ít đường.', DATEADD(DAY, -2, GETDATE()), @SurveyResponseId);

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.PhanHoi
        WHERE MaKH = 1 AND NoiDung = N'Đồ uống ngon, nhân viên thân thiện.'
    )
        INSERT INTO dbo.PhanHoi
        (
            MaKH, MaSP, NoiDung, DanhGia, NgayGui, TrangThaiXL,
            PhanHoiQuanTri, NgayPhanHoiQuanTri
        )
        VALUES
        (
            1, 9, N'Đồ uống ngon, nhân viên thân thiện.', 5,
            DATEADD(DAY, -3, GETDATE()), N'Đã phản hồi',
            N'Cảm ơn bạn đã ủng hộ quán!', DATEADD(DAY, -2, GETDATE())
        );

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.LienHe
        WHERE Email = N'demo@example.com' AND ChuDe = N'Tư vấn đặt tiệc'
    )
        INSERT INTO dbo.LienHe (HoTen, Email, ChuDe, NoiDung, NgayGui, TrangThai, GhiChu)
        VALUES
        (
            N'Khách hàng mẫu', N'demo@example.com', N'Tư vấn đặt tiệc',
            N'Tôi muốn tìm hiểu dịch vụ đặt đồ uống cho nhóm.', DATEADD(DAY, -1, GETDATE()),
            N'Chưa xử lý', NULL
        );

    SELECT N'Khách hàng' AS LoaiDuLieu, COUNT(*) AS SoLuong FROM dbo.KhachHang
    UNION ALL SELECT N'Sản phẩm', COUNT(*) FROM dbo.SanPham
    UNION ALL SELECT N'Biến thể', COUNT(*) FROM dbo.BienTheSanPham
    UNION ALL SELECT N'Hóa đơn', COUNT(*) FROM dbo.HoaDon
    UNION ALL SELECT N'Chương trình khuyến mãi', COUNT(*) FROM dbo.ChuongTrinhKhuyenMai
    UNION ALL SELECT N'Voucher', COUNT(*) FROM dbo.Voucher
    UNION ALL SELECT N'Khảo sát', COUNT(*) FROM dbo.KhaoSat
    UNION ALL SELECT N'Phản hồi', COUNT(*) FROM dbo.PhanHoi
    UNION ALL SELECT N'Phiếu nhập', COUNT(*) FROM dbo.PhieuNhap;
