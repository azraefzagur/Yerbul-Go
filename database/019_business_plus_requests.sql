-- Owner requests and a canonical Plus plan. Apply after 016_create_plus_subscriptions.sql.
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM dbo.SubscriptionPlans WHERE Code = N'plus')
    INSERT INTO dbo.SubscriptionPlans (Code, Name, IsActive) VALUES (N'plus', N'YerbulGo Plus', 1);

IF OBJECT_ID(N'dbo.BusinessPlusRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BusinessPlusRequests (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BusinessPlusRequests PRIMARY KEY,
        BusinessId INT NOT NULL CONSTRAINT FK_BusinessPlusRequests_Businesses REFERENCES dbo.Businesses(Id),
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_BusinessPlusRequests_Status DEFAULT N'pending',
        OwnerNote NVARCHAR(500) NULL,
        AdminNote NVARCHAR(500) NULL,
        ReviewedByUserId INT NULL CONSTRAINT FK_BusinessPlusRequests_Reviewer REFERENCES dbo.Users(Id),
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_BusinessPlusRequests_Created DEFAULT SYSUTCDATETIME(),
        ReviewedAtUtc DATETIME2 NULL,
        CONSTRAINT CK_BusinessPlusRequests_Status CHECK (Status IN (N'pending', N'approved', N'rejected'))
    );
    CREATE UNIQUE INDEX UX_BusinessPlusRequests_OnePending
        ON dbo.BusinessPlusRequests(BusinessId) WHERE Status = N'pending';
    CREATE INDEX IX_BusinessPlusRequests_StatusCreated
        ON dbo.BusinessPlusRequests(Status, CreatedAtUtc DESC);
END;

COMMIT TRANSACTION;
