-- Run with sqlcmd -b against a local database after migrations 016 and 019.
-- All writes are rolled back.
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;

DECLARE @AdminId INT = (SELECT TOP (1) Id FROM dbo.Users WHERE Role = N'admin' AND IsActive = 1 ORDER BY Id);
DECLARE @BusinessId INT = (SELECT TOP (1) b.Id FROM dbo.Businesses b
    WHERE b.IsActive = 1 AND b.IsApproved = 1
      AND NOT EXISTS (SELECT 1 FROM dbo.BusinessSubscriptions s WHERE s.BusinessId = b.Id
          AND s.Status IN (N'pending', N'scheduled', N'active') AND s.ExpiresAtUtc > SYSUTCDATETIME())
    ORDER BY b.Id);
DECLARE @PlanId INT = (SELECT Id FROM dbo.SubscriptionPlans WHERE Code = N'plus' AND IsActive = 1);
IF @AdminId IS NULL OR @BusinessId IS NULL OR @PlanId IS NULL
    THROW 52001, 'Plus smoke test needs an active admin, public business and plan.', 1;

BEGIN TRANSACTION;
INSERT dbo.BusinessPlusRequests (BusinessId, Status) VALUES (@BusinessId, N'pending');
DECLARE @RequestId BIGINT = SCOPE_IDENTITY();
DECLARE @Resource NVARCHAR(255) = N'plus-subscription-business:' + CONVERT(NVARCHAR(20), @BusinessId);
DECLARE @LockResult INT;
EXEC @LockResult = sys.sp_getapplock @Resource = @Resource, @LockMode = N'Exclusive',
    @LockOwner = N'Transaction', @LockTimeout = 10000;
IF @LockResult < 0 THROW 52002, 'Could not lock business.', 1;
EXEC sys.sp_set_session_context @key=N'SubscriptionActorUserId', @value=@AdminId;
EXEC sys.sp_set_session_context @key=N'SubscriptionChangeReason', @value=N'Smoke test';
DECLARE @Now DATETIME2(7) = SYSUTCDATETIME();
INSERT dbo.BusinessSubscriptions (BusinessId, PlanId, Status, StartsAtUtc, ExpiresAtUtc)
VALUES (@BusinessId, @PlanId, N'active', @Now, DATEADD(DAY, 30, @Now));
DECLARE @SubscriptionId BIGINT = SCOPE_IDENTITY();
UPDATE dbo.BusinessPlusRequests SET Status=N'approved', ReviewedByUserId=@AdminId,
    ReviewedAtUtc=SYSUTCDATETIME() WHERE Id=@RequestId;
IF NOT EXISTS (SELECT 1 FROM dbo.SubscriptionAudit WHERE BusinessSubscriptionId=@SubscriptionId AND PerformedByUserId=@AdminId)
    THROW 52003, 'Subscription audit was not created.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.BusinessPlusRequests WHERE Id=@RequestId AND Status=N'approved')
    THROW 52004, 'Request decision was not saved.', 1;
SELECT N'Plus transaction and audit passed' AS Result;
ROLLBACK TRANSACTION;
EXEC sys.sp_set_session_context @key=N'SubscriptionActorUserId', @value=NULL;
EXEC sys.sp_set_session_context @key=N'SubscriptionChangeReason', @value=NULL;
