-- AŞAMA 2: schema only. Review and back up the real database before running.
-- No plan or subscription rows are seeded. Existing Businesses/Payments rows are untouched.
-- Requires dbo.Businesses(Id) and dbo.Users(Id), SQL Server filtered indexes, and DDL permissions.
-- These SET values are also required on future sessions that modify rows in filtered indexes.
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Businesses', N'U') IS NULL OR OBJECT_ID(N'dbo.Users', N'U') IS NULL
        THROW 51020, 'Businesses and Users tables are required.', 1;

    IF OBJECT_ID(N'dbo.SubscriptionPlans') IS NOT NULL
       OR OBJECT_ID(N'dbo.BusinessSubscriptions') IS NOT NULL
       OR OBJECT_ID(N'dbo.SubscriptionAudit') IS NOT NULL
        THROW 51021, 'A subscription table already exists; inspect its schema before applying this migration.', 1;

    CREATE TABLE dbo.SubscriptionPlans (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionPlans PRIMARY KEY,
        Code NVARCHAR(40) COLLATE Latin1_General_100_BIN2 NOT NULL,
        Name NVARCHAR(100) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_SubscriptionPlans_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(7) NOT NULL CONSTRAINT DF_SubscriptionPlans_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_SubscriptionPlans_Code CHECK (
            LEN(LTRIM(RTRIM(Code))) > 0 AND Code = LOWER(Code) AND
            DATALENGTH(Code) = DATALENGTH(LTRIM(RTRIM(Code)))),
        CONSTRAINT CK_SubscriptionPlans_Name CHECK (LEN(LTRIM(RTRIM(Name))) > 0)
    );
    CREATE UNIQUE INDEX UX_SubscriptionPlans_Code ON dbo.SubscriptionPlans(Code);

    CREATE TABLE dbo.BusinessSubscriptions (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BusinessSubscriptions PRIMARY KEY,
        BusinessId INT NOT NULL,
        PlanId INT NOT NULL,
        RenewalOfSubscriptionId BIGINT NULL,
        Status NVARCHAR(20) COLLATE Latin1_General_100_BIN2 NOT NULL,
        StartsAtUtc DATETIME2(7) NOT NULL,
        ExpiresAtUtc DATETIME2(7) NOT NULL,
        CancelledAtUtc DATETIME2(7) NULL,
        CancelAtPeriodEnd BIT NOT NULL CONSTRAINT DF_BusinessSubscriptions_CancelAtPeriodEnd DEFAULT (0),
        PaymentProvider NVARCHAR(50) NULL,
        ExternalSubscriptionId NVARCHAR(200) NULL,
        CreatedAtUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BusinessSubscriptions_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc DATETIME2(7) NOT NULL CONSTRAINT DF_BusinessSubscriptions_UpdatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_BusinessSubscriptions_Businesses FOREIGN KEY (BusinessId) REFERENCES dbo.Businesses(Id),
        CONSTRAINT FK_BusinessSubscriptions_Plans FOREIGN KEY (PlanId) REFERENCES dbo.SubscriptionPlans(Id),
        CONSTRAINT FK_BusinessSubscriptions_Renewal FOREIGN KEY (RenewalOfSubscriptionId)
            REFERENCES dbo.BusinessSubscriptions(Id),
        CONSTRAINT CK_BusinessSubscriptions_Status CHECK (
            Status IN (N'pending', N'scheduled', N'active', N'cancelled', N'expired') AND
            DATALENGTH(Status) = DATALENGTH(LTRIM(RTRIM(Status)))),
        CONSTRAINT CK_BusinessSubscriptions_Dates CHECK (StartsAtUtc < ExpiresAtUtc),
        CONSTRAINT CK_BusinessSubscriptions_Cancellation CHECK (
            ((Status = N'cancelled' AND CancelledAtUtc IS NOT NULL) OR
             (Status <> N'cancelled' AND CancelledAtUtc IS NULL)) AND
            (CancelAtPeriodEnd = 0 OR Status IN (N'scheduled', N'active'))),
        CONSTRAINT CK_BusinessSubscriptions_ProviderRef CHECK (
            (PaymentProvider IS NULL AND ExternalSubscriptionId IS NULL) OR
            (PaymentProvider IS NOT NULL AND ExternalSubscriptionId IS NOT NULL AND
             LEN(LTRIM(RTRIM(PaymentProvider))) > 0 AND LEN(LTRIM(RTRIM(ExternalSubscriptionId))) > 0))
    );
    -- A future scheduled period may coexist with the current active period.
    -- The integrity trigger below rejects overlaps for all reserved periods.
    CREATE INDEX IX_BusinessSubscriptions_Entitlement
        ON dbo.BusinessSubscriptions(BusinessId, StartsAtUtc, ExpiresAtUtc)
        INCLUDE (Status, CancelledAtUtc, CancelAtPeriodEnd, PlanId);
    CREATE INDEX IX_BusinessSubscriptions_BusinessHistory
        ON dbo.BusinessSubscriptions(BusinessId, CreatedAtUtc DESC);
    CREATE INDEX IX_BusinessSubscriptions_PlanId ON dbo.BusinessSubscriptions(PlanId);
    CREATE UNIQUE INDEX UX_BusinessSubscriptions_RenewalOf
        ON dbo.BusinessSubscriptions(RenewalOfSubscriptionId)
        WHERE RenewalOfSubscriptionId IS NOT NULL AND Status <> N'cancelled';
    CREATE UNIQUE INDEX UX_BusinessSubscriptions_ExternalReference
        ON dbo.BusinessSubscriptions(PaymentProvider, ExternalSubscriptionId)
        WHERE PaymentProvider IS NOT NULL AND ExternalSubscriptionId IS NOT NULL;

    CREATE TABLE dbo.SubscriptionAudit (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionAudit PRIMARY KEY,
        BusinessSubscriptionId BIGINT NOT NULL,
        Action NVARCHAR(60) NOT NULL,
        PerformedByUserId INT NULL,
        Reason NVARCHAR(1000) NULL,
        CreatedAtUtc DATETIME2(7) NOT NULL CONSTRAINT DF_SubscriptionAudit_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_SubscriptionAudit_Subscription FOREIGN KEY (BusinessSubscriptionId)
            REFERENCES dbo.BusinessSubscriptions(Id),
        CONSTRAINT FK_SubscriptionAudit_User FOREIGN KEY (PerformedByUserId) REFERENCES dbo.Users(Id),
        CONSTRAINT CK_SubscriptionAudit_Action CHECK (LEN(LTRIM(RTRIM(Action))) > 0)
    );
    CREATE INDEX IX_SubscriptionAudit_SubscriptionCreated
        ON dbo.SubscriptionAudit(BusinessSubscriptionId, CreatedAtUtc DESC);
    CREATE INDEX IX_SubscriptionAudit_PerformedByUserId
        ON dbo.SubscriptionAudit(PerformedByUserId) WHERE PerformedByUserId IS NOT NULL;

    -- CREATE TRIGGER must be the first statement of its batch. Dynamic execution keeps
    -- the trigger creation inside this migration transaction.
    -- Future admin writes must begin a transaction, verify ActiveAdmin, acquire the same
    -- business application lock BEFORE writing, and set SubscriptionActorUserId and
    -- SubscriptionChangeReason in SESSION_CONTEXT on that connection.
    EXEC(N'
CREATE TRIGGER dbo.TR_BusinessSubscriptions_IntegrityAndAudit
ON dbo.BusinessSubscriptions
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(7) = SYSUTCDATETIME();
    DECLARE @ActorUserId INT = TRY_CONVERT(INT, SESSION_CONTEXT(N''SubscriptionActorUserId''));
    DECLARE @Reason NVARCHAR(1000) = TRY_CONVERT(NVARCHAR(1000), SESSION_CONTEXT(N''SubscriptionChangeReason''));
    IF @ActorUserId IS NULL OR NOT EXISTS (
        SELECT 1 FROM dbo.Users
        WHERE Id = @ActorUserId AND Role = N''admin'' AND IsActive = 1)
        THROW 51022, ''An active admin actor is required for subscription changes.'', 1;

    -- A period is immutable once created. Renewal creates another contiguous row.
    IF EXISTS (
        SELECT 1 FROM inserted AS i
        JOIN deleted AS d ON d.Id = i.Id
        WHERE i.BusinessId <> d.BusinessId OR i.PlanId <> d.PlanId OR
              ISNULL(i.RenewalOfSubscriptionId, -1) <> ISNULL(d.RenewalOfSubscriptionId, -1) OR
              i.StartsAtUtc <> d.StartsAtUtc OR i.ExpiresAtUtc <> d.ExpiresAtUtc OR
              i.CreatedAtUtc <> d.CreatedAtUtc)
        THROW 51023, ''Subscription business, plan and period cannot be changed.'', 1;

    -- A renewal references its predecessor and starts exactly at that period''s end.
    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN dbo.BusinessSubscriptions AS previousPeriod
          ON previousPeriod.Id = i.RenewalOfSubscriptionId
        -- A cancelled child may be withdrawn in the same multirow UPDATE as its parent.
        WHERE i.RenewalOfSubscriptionId IS NOT NULL AND i.Status <> N''cancelled'' AND
              (previousPeriod.Id IS NULL OR previousPeriod.BusinessId <> i.BusinessId OR
               previousPeriod.ExpiresAtUtc <> i.StartsAtUtc OR
               previousPeriod.Status = N''cancelled''))
        THROW 51031, ''A renewal must start at the previous business period end.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS i
        JOIN deleted AS d ON d.Id = i.Id
        WHERE (d.Status = N''pending'' AND i.Status NOT IN (N''pending'', N''scheduled'', N''active'', N''cancelled'')) OR
              (d.Status = N''scheduled'' AND i.Status NOT IN (N''scheduled'', N''active'', N''cancelled'', N''expired'')) OR
              (d.Status = N''active'' AND i.Status NOT IN (N''active'', N''cancelled'', N''expired'')) OR
              (d.Status IN (N''cancelled'', N''expired'') AND i.Status <> d.Status))
        THROW 51024, ''Invalid subscription status transition.'', 1;

    -- Terminal rows and their cancellation timestamps are immutable. A cancellation
    -- timestamp may only be supplied on the one transition into cancelled.
    IF EXISTS (
        SELECT 1 FROM inserted AS i
        JOIN deleted AS d ON d.Id = i.Id
        WHERE d.Status IN (N''cancelled'', N''expired'') OR
              (i.Status <> N''cancelled'' AND i.CancelledAtUtc IS NOT NULL) OR
              i.UpdatedAtUtc < d.UpdatedAtUtc)
        THROW 51035, ''Terminal history and cancellation timestamps cannot be changed.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id = i.Id
        WHERE (d.Id IS NULL AND i.Status IN (N''cancelled'', N''expired'')) OR
              i.UpdatedAtUtc < i.CreatedAtUtc)
        THROW 51036, ''A new period cannot be terminal and timestamps must be ordered.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id = i.Id
        WHERE (i.Status = N''expired'' AND i.ExpiresAtUtc > @NowUtc) OR
              (i.Status = N''active'' AND (d.Id IS NULL OR d.Status <> N''active'') AND
               (i.StartsAtUtc > @NowUtc OR i.ExpiresAtUtc <= @NowUtc)))
        THROW 51034, ''An active period must be current; a period cannot expire early.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id = i.Id
        WHERE i.Status = N''cancelled'' AND
              (d.Id IS NULL OR i.CancelledAtUtc > @NowUtc OR
               i.CancelledAtUtc < DATEADD(MINUTE, -5, @NowUtc) OR
               (d.Status = N''active'' AND
                (i.CancelledAtUtc < i.StartsAtUtc OR i.CancelledAtUtc >= i.ExpiresAtUtc))))
        THROW 51025, ''Cancellation needs a valid current UTC time.'', 1;

    IF NULLIF(LTRIM(RTRIM(@Reason)), N'''') IS NULL AND EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id = i.Id
        WHERE i.Status = N''cancelled'' OR
              (d.Id IS NULL AND i.CancelAtPeriodEnd = 1) OR
              (d.Id IS NOT NULL AND i.CancelAtPeriodEnd <> d.CancelAtPeriodEnd))
        THROW 51037, ''Cancellation or revocation requires an audit reason.'', 1;

    -- Serialize validation per business. The future admin transaction must take this
    -- lock before its first INSERT/UPDATE to avoid avoidable deadlocks.
    DECLARE @BusinessId INT, @LockResult INT, @Resource NVARCHAR(255);
    DECLARE affected_businesses CURSOR LOCAL FAST_FORWARD FOR
        SELECT BusinessId FROM inserted GROUP BY BusinessId ORDER BY BusinessId;
    OPEN affected_businesses;
    FETCH NEXT FROM affected_businesses INTO @BusinessId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @Resource = N''plus-subscription-business:'' + CONVERT(NVARCHAR(20), @BusinessId);
        EXEC @LockResult = sys.sp_getapplock
            @Resource = @Resource, @LockMode = ''Exclusive'',
            @LockOwner = ''Transaction'', @LockTimeout = 10000;
        IF @LockResult < 0
            THROW 51026, ''Could not lock business subscription periods.'', 1;
        FETCH NEXT FROM affected_businesses INTO @BusinessId;
    END;
    CLOSE affected_businesses;
    DEALLOCATE affected_businesses;

    -- All periods reserve their interval. Emergency cancellation truncates the
    -- effective interval at CancelledAtUtc; cancellation before start reserves none.
    IF EXISTS (
        SELECT 1
        FROM dbo.BusinessSubscriptions AS a WITH (UPDLOCK, HOLDLOCK)
        JOIN dbo.BusinessSubscriptions AS b WITH (UPDLOCK, HOLDLOCK)
          ON b.BusinessId = a.BusinessId AND b.Id > a.Id
        CROSS APPLY (VALUES (CASE WHEN a.Status = N''cancelled'' AND a.CancelledAtUtc < a.ExpiresAtUtc
                                  THEN a.CancelledAtUtc ELSE a.ExpiresAtUtc END)) AS ae(EndUtc)
        CROSS APPLY (VALUES (CASE WHEN b.Status = N''cancelled'' AND b.CancelledAtUtc < b.ExpiresAtUtc
                                  THEN b.CancelledAtUtc ELSE b.ExpiresAtUtc END)) AS be(EndUtc)
        WHERE a.BusinessId IN (SELECT BusinessId FROM inserted)
          AND a.StartsAtUtc < ae.EndUtc AND b.StartsAtUtc < be.EndUtc
          AND a.StartsAtUtc < be.EndUtc AND b.StartsAtUtc < ae.EndUtc)
        THROW 51027, ''Business subscription periods overlap.'', 1;

    -- During the remaining current period, normal cancellation cannot leave ANY
    -- later entitlement-capable period, linked renewal or otherwise.
    IF EXISTS (
        SELECT 1 FROM dbo.BusinessSubscriptions AS currentPeriod WITH (UPDLOCK, HOLDLOCK)
        JOIN dbo.BusinessSubscriptions AS nextPeriod WITH (UPDLOCK, HOLDLOCK)
          ON nextPeriod.BusinessId = currentPeriod.BusinessId
         AND nextPeriod.Id <> currentPeriod.Id
         AND nextPeriod.StartsAtUtc >= currentPeriod.ExpiresAtUtc
         AND nextPeriod.Status IN (N''pending'', N''scheduled'', N''active'')
        WHERE currentPeriod.CancelAtPeriodEnd = 1
          AND currentPeriod.ExpiresAtUtc > @NowUtc
          AND currentPeriod.BusinessId IN (SELECT BusinessId FROM inserted))
        THROW 51028, ''Cancel all future periods before period-end cancellation.'', 1;

    -- An emergency cancellation must withdraw ALL existing future periods for the
    -- business, including periods that do not reference this row as their parent.
    IF EXISTS (
        SELECT 1 FROM inserted AS currentPeriod
        JOIN deleted AS oldPeriod ON oldPeriod.Id = currentPeriod.Id
        JOIN dbo.BusinessSubscriptions AS nextPeriod WITH (UPDLOCK, HOLDLOCK)
          ON nextPeriod.BusinessId = currentPeriod.BusinessId
         AND nextPeriod.Id <> currentPeriod.Id
         AND nextPeriod.StartsAtUtc >= currentPeriod.CancelledAtUtc
         AND nextPeriod.Status IN (N''pending'', N''scheduled'', N''active'')
        WHERE oldPeriod.Status = N''active'' AND currentPeriod.Status = N''cancelled'')
        THROW 51032, ''Cancel all future periods before emergency cancellation.'', 1;

    -- The trigger runs in the same transaction as the subscription mutation.
    INSERT INTO dbo.SubscriptionAudit
        (BusinessSubscriptionId, Action, PerformedByUserId, Reason, CreatedAtUtc)
    SELECT i.Id,
           CASE WHEN d.Id IS NULL THEN N''created''
                WHEN i.Status = N''cancelled'' AND d.Status = N''active'' THEN N''emergency_cancel''
                WHEN i.Status = N''cancelled'' AND d.Status = N''scheduled'' THEN N''scheduled_cancel''
                WHEN i.Status = N''cancelled'' AND d.Status = N''pending'' THEN N''pending_cancel''
                WHEN i.CancelAtPeriodEnd = 1 AND d.CancelAtPeriodEnd = 0 THEN N''cancel_at_period_end''
                WHEN i.CancelAtPeriodEnd = 0 AND d.CancelAtPeriodEnd = 1 THEN N''cancellation_revoked''
                WHEN i.Status <> d.Status THEN N''status_changed''
                ELSE N''updated'' END,
           @ActorUserId, @Reason, SYSUTCDATETIME()
    FROM inserted AS i LEFT JOIN deleted AS d ON d.Id = i.Id;
END');

    EXEC(N'
CREATE TRIGGER dbo.TR_BusinessSubscriptions_NoDelete
ON dbo.BusinessSubscriptions
AFTER DELETE
AS
BEGIN
    THROW 51029, ''Subscription history cannot be deleted.'', 1;
END');

    EXEC(N'
CREATE TRIGGER dbo.TR_SubscriptionAudit_Immutable
ON dbo.SubscriptionAudit
AFTER UPDATE, DELETE
AS
BEGIN
    THROW 51033, ''Subscription audit history cannot be changed or deleted.'', 1;
END');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
