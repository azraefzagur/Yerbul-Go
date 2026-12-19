-- Execution Phase 3: transactional email outbox.
-- Backward compatible: creates a new table only; no existing table, column or
-- row is changed. Idempotent: safe to run more than once.
-- Apply to an isolated integration database first. Operational deployment is a
-- separate, deliberate step (see docs/EMAIL_INFRASTRUCTURE.md, "Migration").
--
-- Security rules for this table:
--   * PayloadJson holds ONLY non-sensitive template parameters (names,
--     business names, dates). Never passwords, JWTs, reset/verification tokens
--     or complete sensitive action URLs.
--   * ProtectedPayload holds sensitive parameters encrypted with ASP.NET Core
--     Data Protection (time-limited). The database never sees plaintext.
--   * LastError is sanitised by the application (no credentials, no bodies).
IF OBJECT_ID(N'dbo.EmailOutbox', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailOutbox (
        Id                UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_EmailOutbox PRIMARY KEY NONCLUSTERED,
        Sequence          BIGINT IDENTITY(1,1) NOT NULL,
        IdempotencyKey    NVARCHAR(200)    NULL,
        UserId            INT              NULL,
        RecipientAddress  NVARCHAR(320)    NOT NULL,
        RecipientName     NVARCHAR(200)    NULL,
        TemplateKey       NVARCHAR(64)     NOT NULL,
        Language          NVARCHAR(5)      NOT NULL,
        PayloadJson       NVARCHAR(MAX)    NOT NULL CONSTRAINT DF_EmailOutbox_Payload DEFAULT N'{}',
        ProtectedPayload  NVARCHAR(MAX)    NULL,
        Status            NVARCHAR(16)     NOT NULL CONSTRAINT DF_EmailOutbox_Status DEFAULT N'Pending',
        AttemptCount      INT              NOT NULL CONSTRAINT DF_EmailOutbox_Attempts DEFAULT 0,
        MaxAttempts       INT              NOT NULL,
        CreatedAtUtc      DATETIME2(7)     NOT NULL CONSTRAINT DF_EmailOutbox_Created DEFAULT SYSUTCDATETIME(),
        NextAttemptAtUtc  DATETIME2(7)     NOT NULL,
        ExpiresAtUtc      DATETIME2(7)     NULL,
        LockId            UNIQUEIDENTIFIER NULL,
        LockedUntilUtc    DATETIME2(7)     NULL,
        LastAttemptAtUtc  DATETIME2(7)     NULL,
        SentAtUtc         DATETIME2(7)     NULL,
        CompletedAtUtc    DATETIME2(7)     NULL,
        ProviderMessageId NVARCHAR(256)    NULL,
        LastError         NVARCHAR(1000)   NULL,
        CONSTRAINT CK_EmailOutbox_Status CHECK (Status IN (N'Pending', N'Processing', N'Sent', N'Failed', N'Cancelled')),
        CONSTRAINT CK_EmailOutbox_Language CHECK (Language IN (N'tr', N'en', N'ar')),
        CONSTRAINT CK_EmailOutbox_Attempts CHECK (AttemptCount >= 0 AND MaxAttempts BETWEEN 1 AND 20),
        CONSTRAINT CK_EmailOutbox_Lease CHECK
            ((Status = N'Processing' AND LockId IS NOT NULL AND LockedUntilUtc IS NOT NULL) OR
             (Status <> N'Processing' AND LockId IS NULL AND LockedUntilUtc IS NULL)),
        CONSTRAINT CK_EmailOutbox_Sent CHECK (Status <> N'Sent' OR SentAtUtc IS NOT NULL)
    );

    -- Clustered on an ever-increasing key so inserts do not fragment.
    CREATE UNIQUE CLUSTERED INDEX CIX_EmailOutbox_Sequence ON dbo.EmailOutbox(Sequence);

    -- Work queue: pending messages due now and processing messages whose lease expired.
    CREATE INDEX IX_EmailOutbox_Due ON dbo.EmailOutbox(Status, NextAttemptAtUtc)
        INCLUDE (LockedUntilUtc, ExpiresAtUtc, AttemptCount, MaxAttempts);

    -- Retention cleanup of finished messages.
    CREATE INDEX IX_EmailOutbox_Completed ON dbo.EmailOutbox(CompletedAtUtc)
        WHERE CompletedAtUtc IS NOT NULL;

    -- Duplicate prevention for callers that supply an idempotency key.
    CREATE UNIQUE INDEX UX_EmailOutbox_IdempotencyKey ON dbo.EmailOutbox(IdempotencyKey)
        WHERE IdempotencyKey IS NOT NULL;
END;
GO
