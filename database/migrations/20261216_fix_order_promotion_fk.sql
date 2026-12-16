SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @LegacyPromotionForeignKey sysname;
    SELECT TOP (1) @LegacyPromotionForeignKey = fk.name
    FROM sys.foreign_keys AS fk
    INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
    WHERE fk.parent_object_id = OBJECT_ID(N'dbo.HoaDon')
      AND COL_NAME(fkc.parent_object_id, fkc.parent_column_id) = N'MaCTKM'
      AND OBJECT_NAME(fkc.referenced_object_id) IN (N'chitietkm', N'ChiTietKM');

    IF @LegacyPromotionForeignKey IS NOT NULL
    BEGIN
        DECLARE @DropLegacyPromotionForeignKeySql nvarchar(500) =
            N'ALTER TABLE dbo.HoaDon DROP CONSTRAINT ' + QUOTENAME(@LegacyPromotionForeignKey);
        EXEC sys.sp_executesql @DropLegacyPromotionForeignKeySql;
    END;

    IF OBJECT_ID(N'dbo.ChuongTrinhKhuyenMai', N'U') IS NULL
        THROW 50001, N'Không tìm thấy bảng ChuongTrinhKhuyenMai.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.foreign_keys AS fk
        INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
        WHERE fk.parent_object_id = OBJECT_ID(N'dbo.HoaDon')
          AND COL_NAME(fkc.parent_object_id, fkc.parent_column_id) = N'MaCTKM'
          AND fkc.referenced_object_id = OBJECT_ID(N'dbo.ChuongTrinhKhuyenMai')
          AND COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) = N'MaCTKM'
    )
    BEGIN
        ALTER TABLE dbo.HoaDon WITH CHECK
        ADD CONSTRAINT FK_HoaDon_ChuongTrinhKhuyenMai
            FOREIGN KEY (MaCTKM) REFERENCES dbo.ChuongTrinhKhuyenMai (MaCTKM);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
