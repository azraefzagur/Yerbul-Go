SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.AdminBusinessDecisions', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.AdminBusinessDecisions (
            Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AdminBusinessDecisions PRIMARY KEY,
            BusinessId INT NOT NULL,
            AdminUserId INT NOT NULL,
            Decision NVARCHAR(20) NOT NULL,
            Reason NVARCHAR(1000) NULL,
            DecisionAtUtc DATETIME2 NOT NULL CONSTRAINT DF_AdminBusinessDecisions_DecisionAtUtc DEFAULT SYSUTCDATETIME(),
            CONSTRAINT FK_AdminBusinessDecisions_Businesses FOREIGN KEY (BusinessId) REFERENCES dbo.Businesses(Id),
            CONSTRAINT FK_AdminBusinessDecisions_Users FOREIGN KEY (AdminUserId) REFERENCES dbo.Users(Id),
            CONSTRAINT CK_AdminBusinessDecisions_Decision CHECK (Decision IN (N'approved', N'rejected')),
            CONSTRAINT CK_AdminBusinessDecisions_Reason CHECK (
                (Decision = N'approved' AND Reason IS NULL) OR
                (Decision = N'rejected' AND Reason IS NOT NULL AND LEN(LTRIM(RTRIM(Reason))) > 0)
            )
        );
    END;

    IF COL_LENGTH(N'dbo.AdminBusinessDecisions', N'BusinessId') IS NULL
        OR COL_LENGTH(N'dbo.AdminBusinessDecisions', N'AdminUserId') IS NULL
        OR COL_LENGTH(N'dbo.AdminBusinessDecisions', N'Decision') IS NULL
        OR COL_LENGTH(N'dbo.AdminBusinessDecisions', N'Reason') IS NULL
        OR COL_LENGTH(N'dbo.AdminBusinessDecisions', N'DecisionAtUtc') IS NULL
        THROW 51015, 'Existing AdminBusinessDecisions table has an incompatible schema.', 1;

    IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.AdminBusinessDecisions') AND name = N'PK_AdminBusinessDecisions' AND type = 'PK')
        THROW 51019, 'AdminBusinessDecisions primary key is missing.', 1;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.AdminBusinessDecisions') AND name = N'FK_AdminBusinessDecisions_Businesses')
        OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.AdminBusinessDecisions') AND name = N'FK_AdminBusinessDecisions_Users')
        THROW 51016, 'AdminBusinessDecisions foreign keys are missing.', 1;

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.AdminBusinessDecisions') AND name = N'CK_AdminBusinessDecisions_Decision')
        OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.AdminBusinessDecisions') AND name = N'CK_AdminBusinessDecisions_Reason')
        THROW 51018, 'AdminBusinessDecisions decision constraints are missing.', 1;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AdminBusinessDecisions') AND name = N'UX_AdminBusinessDecisions_BusinessId')
        CREATE UNIQUE INDEX UX_AdminBusinessDecisions_BusinessId ON dbo.AdminBusinessDecisions(BusinessId);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AdminBusinessDecisions') AND name = N'IX_AdminBusinessDecisions_AdminUserId')
        CREATE INDEX IX_AdminBusinessDecisions_AdminUserId ON dbo.AdminBusinessDecisions(AdminUserId);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AdminBusinessDecisions') AND name = N'UX_AdminBusinessDecisions_BusinessId' AND is_unique = 1)
        THROW 51017, 'AdminBusinessDecisions unique business index is missing.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
