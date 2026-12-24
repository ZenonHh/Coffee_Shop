-- Repair survey schema on an existing database without dropping survey data.
-- Select the application database before running this script.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.KhaoSat', N'U') IS NULL
        THROW 51010, N'dbo.KhaoSat was not found in the selected database. Check the connection string and SQL Server instance.', 1;
    IF OBJECT_ID(N'dbo.CauHoiKhaoSat', N'U') IS NULL
        THROW 51011, N'dbo.CauHoiKhaoSat was not found in the selected database.', 1;
    IF OBJECT_ID(N'dbo.CauTraLoi', N'U') IS NULL
        THROW 51012, N'dbo.CauTraLoi was not found in the selected database.', 1;
    IF OBJECT_ID(N'dbo.KhachHang', N'U') IS NULL
        THROW 51013, N'dbo.KhachHang was not found in the selected database.', 1;

    IF COL_LENGTH(N'dbo.KhaoSat', N'DoiTuong') IS NULL
    BEGIN
        ALTER TABLE dbo.KhaoSat
            ADD DoiTuong nvarchar(20) NOT NULL
                CONSTRAINT DF_KhaoSat_DoiTuong DEFAULT (N'TatCa') WITH VALUES;
    END
    ELSE
    BEGIN
        EXEC sys.sp_executesql
            N'UPDATE dbo.KhaoSat SET DoiTuong = N''TatCa'' WHERE DoiTuong IS NULL;';

        IF EXISTS
        (
            SELECT 1
            FROM sys.columns
            WHERE object_id = OBJECT_ID(N'dbo.KhaoSat')
              AND name = N'DoiTuong'
              AND is_nullable = 1
        )
            EXEC sys.sp_executesql
                N'ALTER TABLE dbo.KhaoSat ALTER COLUMN DoiTuong nvarchar(20) NOT NULL;';

        IF NOT EXISTS
        (
            SELECT 1
            FROM sys.default_constraints AS defaults
            INNER JOIN sys.columns AS columns
                ON columns.object_id = defaults.parent_object_id
               AND columns.column_id = defaults.parent_column_id
            WHERE defaults.parent_object_id = OBJECT_ID(N'dbo.KhaoSat')
              AND columns.name = N'DoiTuong'
        )
            EXEC sys.sp_executesql
                N'ALTER TABLE dbo.KhaoSat ADD CONSTRAINT DF_KhaoSat_DoiTuong DEFAULT (N''TatCa'') FOR DoiTuong;';
    END;

    IF COL_LENGTH(N'dbo.CauHoiKhaoSat', N'ThuTu') IS NULL
        ALTER TABLE dbo.CauHoiKhaoSat ADD ThuTu int NULL;

    EXEC sys.sp_executesql N'
        ;WITH OrderedQuestions AS
        (
            SELECT MaCauHoi,
                   ROW_NUMBER() OVER (PARTITION BY MaKhaoSat ORDER BY MaCauHoi) AS QuestionOrder
            FROM dbo.CauHoiKhaoSat
        )
        UPDATE question
        SET ThuTu = ordered.QuestionOrder
        FROM dbo.CauHoiKhaoSat AS question
        INNER JOIN OrderedQuestions AS ordered ON ordered.MaCauHoi = question.MaCauHoi;';
    EXEC sys.sp_executesql
        N'ALTER TABLE dbo.CauHoiKhaoSat ALTER COLUMN ThuTu int NOT NULL;';

    UPDATE dbo.CauHoiKhaoSat
    SET LoaiCauHoi = CASE LoaiCauHoi
        WHEN N'TRAC_NGHIEM' THEN N'SAO'
        WHEN N'TEXT' THEN N'TU_LUAN'
        ELSE LoaiCauHoi
    END
    WHERE LoaiCauHoi IN (N'TRAC_NGHIEM', N'TEXT');

    IF OBJECT_ID(N'dbo.DoiTuongKhaoSat', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.DoiTuongKhaoSat
        (
            MaKhaoSat int NOT NULL,
            MaKH int NOT NULL,
            CONSTRAINT PK_DoiTuongKhaoSat PRIMARY KEY (MaKhaoSat, MaKH),
            CONSTRAINT FK_DoiTuongKhaoSat_KhaoSat_MaKhaoSat
                FOREIGN KEY (MaKhaoSat) REFERENCES dbo.KhaoSat(MaKhaoSat) ON DELETE CASCADE,
            CONSTRAINT FK_DoiTuongKhaoSat_KhachHang_MaKH
                FOREIGN KEY (MaKH) REFERENCES dbo.KhachHang(MaKH)
        );
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_DoiTuongKhaoSat_MaKH'
          AND object_id = OBJECT_ID(N'dbo.DoiTuongKhaoSat')
    )
        CREATE INDEX IX_DoiTuongKhaoSat_MaKH ON dbo.DoiTuongKhaoSat(MaKH);

    IF OBJECT_ID(N'dbo.LuotThamGiaKhaoSat', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.LuotThamGiaKhaoSat
        (
            MaLuotTraLoi int IDENTITY(1,1) NOT NULL,
            MaKhaoSat int NOT NULL,
            MaKH int NOT NULL,
            NgayHoanThanh datetime2 NOT NULL,
            CONSTRAINT PK_LuotThamGiaKhaoSat PRIMARY KEY (MaLuotTraLoi),
            CONSTRAINT FK_LuotThamGiaKhaoSat_KhaoSat_MaKhaoSat
                FOREIGN KEY (MaKhaoSat) REFERENCES dbo.KhaoSat(MaKhaoSat) ON DELETE CASCADE,
            CONSTRAINT FK_LuotThamGiaKhaoSat_KhachHang_MaKH
                FOREIGN KEY (MaKH) REFERENCES dbo.KhachHang(MaKH)
        );
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_LuotThamGiaKhaoSat_MaKH'
          AND object_id = OBJECT_ID(N'dbo.LuotThamGiaKhaoSat')
    )
        CREATE INDEX IX_LuotThamGiaKhaoSat_MaKH ON dbo.LuotThamGiaKhaoSat(MaKH);

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_LuotThamGiaKhaoSat_MaKhaoSat_MaKH'
          AND object_id = OBJECT_ID(N'dbo.LuotThamGiaKhaoSat')
    )
        CREATE UNIQUE INDEX IX_LuotThamGiaKhaoSat_MaKhaoSat_MaKH
            ON dbo.LuotThamGiaKhaoSat(MaKhaoSat, MaKH);

    IF OBJECT_ID(N'dbo.DapAnLuaChonKhaoSat', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.DapAnLuaChonKhaoSat
        (
            MaLuaChon int IDENTITY(1,1) NOT NULL,
            MaCauHoi int NOT NULL,
            NoiDung nvarchar(255) NOT NULL,
            ThuTu int NOT NULL,
            CONSTRAINT PK_DapAnLuaChonKhaoSat PRIMARY KEY (MaLuaChon),
            CONSTRAINT FK_DapAnLuaChonKhaoSat_CauHoiKhaoSat_MaCauHoi
                FOREIGN KEY (MaCauHoi) REFERENCES dbo.CauHoiKhaoSat(MaCauHoi) ON DELETE CASCADE
        );
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_DapAnLuaChonKhaoSat_MaCauHoi'
          AND object_id = OBJECT_ID(N'dbo.DapAnLuaChonKhaoSat')
    )
        CREATE INDEX IX_DapAnLuaChonKhaoSat_MaCauHoi
            ON dbo.DapAnLuaChonKhaoSat(MaCauHoi);

    IF COL_LENGTH(N'dbo.CauTraLoi', N'MaLuotTraLoi') IS NULL
        ALTER TABLE dbo.CauTraLoi ADD MaLuotTraLoi int NULL;

    IF COL_LENGTH(N'dbo.CauTraLoi', N'MaLoiMoi') IS NOT NULL
       AND EXISTS
       (
           SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID(N'dbo.CauTraLoi')
             AND name = N'MaLoiMoi'
             AND is_nullable = 0
       )
        EXEC sys.sp_executesql
            N'ALTER TABLE dbo.CauTraLoi ALTER COLUMN MaLoiMoi int NULL;';

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_CauTraLoi_MaLuotTraLoi'
          AND object_id = OBJECT_ID(N'dbo.CauTraLoi')
    )
        CREATE INDEX IX_CauTraLoi_MaLuotTraLoi ON dbo.CauTraLoi(MaLuotTraLoi);

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.foreign_keys
        WHERE name = N'FK_CauTraLoi_LuotThamGiaKhaoSat_MaLuotTraLoi'
          AND parent_object_id = OBJECT_ID(N'dbo.CauTraLoi')
    )
        ALTER TABLE dbo.CauTraLoi
            ADD CONSTRAINT FK_CauTraLoi_LuotThamGiaKhaoSat_MaLuotTraLoi
                FOREIGN KEY (MaLuotTraLoi)
                REFERENCES dbo.LuotThamGiaKhaoSat(MaLuotTraLoi);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;

SELECT
    DB_NAME() AS DatabaseName,
    COL_LENGTH(N'dbo.KhaoSat', N'DoiTuong') AS DoiTuongColumnLength,
    OBJECT_ID(N'dbo.LuotThamGiaKhaoSat', N'U') AS SurveyResponseTableId,
    OBJECT_ID(N'dbo.DoiTuongKhaoSat', N'U') AS SurveyAudienceTableId,
    OBJECT_ID(N'dbo.DapAnLuaChonKhaoSat', N'U') AS SurveyOptionTableId;
