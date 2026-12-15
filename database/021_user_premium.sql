-- Individual Premium is separate from business subscriptions.
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM dbo.SubscriptionPlans WHERE Code = N'user_premium')
    INSERT dbo.SubscriptionPlans (Code, Name, IsActive)
    VALUES (N'user_premium', N'YerBulGo Premium', 1);

IF OBJECT_ID(N'dbo.UserPremiumSubscriptions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserPremiumSubscriptions (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserPremiumSubscriptions PRIMARY KEY,
        UserId INT NOT NULL CONSTRAINT FK_UserPremiumSubscriptions_Users REFERENCES dbo.Users(Id),
        PlanId INT NOT NULL CONSTRAINT FK_UserPremiumSubscriptions_Plans REFERENCES dbo.SubscriptionPlans(Id),
        Status NVARCHAR(20) NOT NULL,
        StartsAtUtc DATETIME2(7) NOT NULL,
        ExpiresAtUtc DATETIME2(7) NOT NULL,
        CancelledAtUtc DATETIME2(7) NULL,
        GrantedByUserId INT NOT NULL CONSTRAINT FK_UserPremiumSubscriptions_Granter REFERENCES dbo.Users(Id),
        CancelledByUserId INT NULL CONSTRAINT FK_UserPremiumSubscriptions_Canceller REFERENCES dbo.Users(Id),
        CreatedAtUtc DATETIME2(7) NOT NULL CONSTRAINT DF_UserPremiumSubscriptions_Created DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_UserPremiumSubscriptions_Status CHECK (Status IN (N'active', N'cancelled')),
        CONSTRAINT CK_UserPremiumSubscriptions_Dates CHECK (StartsAtUtc < ExpiresAtUtc),
        CONSTRAINT CK_UserPremiumSubscriptions_Cancel CHECK
            ((Status = N'active' AND CancelledAtUtc IS NULL AND CancelledByUserId IS NULL) OR
             (Status = N'cancelled' AND CancelledAtUtc IS NOT NULL AND CancelledByUserId IS NOT NULL))
    );
    CREATE INDEX IX_UserPremiumSubscriptions_Entitlement
        ON dbo.UserPremiumSubscriptions(UserId, StartsAtUtc, ExpiresAtUtc)
        INCLUDE (Status, CancelledAtUtc, PlanId);
END;

IF OBJECT_ID(N'dbo.UserPremiumRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserPremiumRequests (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserPremiumRequests PRIMARY KEY,
        UserId INT NOT NULL CONSTRAINT FK_UserPremiumRequests_Users REFERENCES dbo.Users(Id),
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_UserPremiumRequests_Status DEFAULT N'pending',
        AdminNote NVARCHAR(500) NULL,
        ReviewedByUserId INT NULL CONSTRAINT FK_UserPremiumRequests_Reviewer REFERENCES dbo.Users(Id),
        CreatedAtUtc DATETIME2(7) NOT NULL CONSTRAINT DF_UserPremiumRequests_Created DEFAULT SYSUTCDATETIME(),
        ReviewedAtUtc DATETIME2(7) NULL,
        CONSTRAINT CK_UserPremiumRequests_Status CHECK (Status IN (N'pending', N'approved', N'rejected'))
    );
    CREATE UNIQUE INDEX UX_UserPremiumRequests_OnePending
        ON dbo.UserPremiumRequests(UserId) WHERE Status = N'pending';
    CREATE INDEX IX_UserPremiumRequests_StatusCreated
        ON dbo.UserPremiumRequests(Status, CreatedAtUtc DESC);
END;

COMMIT TRANSACTION;
