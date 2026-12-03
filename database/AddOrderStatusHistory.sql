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
