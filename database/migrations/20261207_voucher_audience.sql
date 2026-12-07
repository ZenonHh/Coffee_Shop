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
