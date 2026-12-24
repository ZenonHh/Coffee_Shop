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
