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
