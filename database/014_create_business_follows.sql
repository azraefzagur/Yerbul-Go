-- Apply manually after reviewing the target database. Safe to run again.
SET XACT_ABORT ON;
BEGIN TRY
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.BusinessFollows', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BusinessFollows (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BusinessFollows PRIMARY KEY,
        UserId INT NOT NULL,
        BusinessId INT NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_BusinessFollows_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_BusinessFollows_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        CONSTRAINT FK_BusinessFollows_Businesses FOREIGN KEY (BusinessId) REFERENCES dbo.Businesses(Id) ON DELETE CASCADE
    );
END;

-- Do not silently accept an unrelated or partially created table with this name.
IF COL_LENGTH(N'dbo.BusinessFollows', N'Id') IS NULL
   OR COL_LENGTH(N'dbo.BusinessFollows', N'UserId') IS NULL
   OR COL_LENGTH(N'dbo.BusinessFollows', N'BusinessId') IS NULL
   OR COL_LENGTH(N'dbo.BusinessFollows', N'CreatedAt') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.BusinessFollows') AND referenced_object_id = OBJECT_ID(N'dbo.Users') AND name = N'FK_BusinessFollows_Users' AND delete_referential_action = 1)
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.BusinessFollows') AND referenced_object_id = OBJECT_ID(N'dbo.Businesses') AND name = N'FK_BusinessFollows_Businesses' AND delete_referential_action = 1)
BEGIN
    THROW 50001, 'Existing BusinessFollows schema needs manual review.', 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.BusinessFollows') AND name = N'UX_BusinessFollows_User_Business')
    CREATE UNIQUE INDEX UX_BusinessFollows_User_Business ON dbo.BusinessFollows(UserId, BusinessId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.BusinessFollows') AND name = N'IX_BusinessFollows_Business')
    CREATE INDEX IX_BusinessFollows_Business ON dbo.BusinessFollows(BusinessId);

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes i
    WHERE i.object_id = OBJECT_ID(N'dbo.BusinessFollows')
      AND i.name = N'UX_BusinessFollows_User_Business'
      AND i.is_unique = 1 AND i.has_filter = 0
      AND (SELECT COUNT(*) FROM sys.index_columns ic WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal > 0) = 2
      AND EXISTS (SELECT 1 FROM sys.index_columns ic WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'UserId', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 2 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'BusinessId', 'ColumnId'))
)
BEGIN
    THROW 50002, 'Business follow uniqueness index needs manual review.', 1;
END;

COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
