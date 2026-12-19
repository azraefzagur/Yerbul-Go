-- Email verification and verified email change (roadmap §3.2).
-- Backward compatible and idempotent: safe to run more than once.
-- Apply to an isolated integration database first. Operational deployment is
-- a separate, deliberate step.
--
-- Users.EmailConfirmed already exists (001). Existing accounts keep their
-- current value (normally 0) and can verify from the profile page; nothing is
-- blocked for unverified accounts.
SET QUOTED_IDENTIFIER ON;
GO

-- One row per emailed link. Only the SHA-256 hash of the token is stored; the
-- link itself only travels encrypted through the email outbox.
--   Purpose 'verify': Email is the address being verified (must still be the
--                     account's address when the link is used).
--   Purpose 'change': Email is the requested NEW address; the account's
--                     address changes only when this link is used.
IF OBJECT_ID(N'dbo.EmailVerificationTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailVerificationTokens (
        Id            BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmailVerificationTokens PRIMARY KEY,
        UserId        INT           NOT NULL CONSTRAINT FK_EmailVerificationTokens_Users REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        Purpose       NVARCHAR(10)  NOT NULL,
        Email         NVARCHAR(256) NOT NULL,
        TokenHash     BINARY(32)    NOT NULL,
        IssuedAtUtc   DATETIME2(3)  NOT NULL CONSTRAINT DF_EmailVerificationTokens_IssuedAt DEFAULT SYSUTCDATETIME(),
        ExpiresAtUtc  DATETIME2(3)  NOT NULL,
        ConsumedAtUtc DATETIME2(3)  NULL,
        IssuedByIp    NVARCHAR(45)  NULL,
        CONSTRAINT UX_EmailVerificationTokens_TokenHash UNIQUE (TokenHash),
        CONSTRAINT CK_EmailVerificationTokens_Purpose CHECK (Purpose IN (N'verify', N'change')),
        CONSTRAINT CK_EmailVerificationTokens_Expiry CHECK (ExpiresAtUtc > IssuedAtUtc)
    );
    CREATE INDEX IX_EmailVerificationTokens_User
        ON dbo.EmailVerificationTokens(UserId, Purpose, IssuedAtUtc DESC);
END
GO
