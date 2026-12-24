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
