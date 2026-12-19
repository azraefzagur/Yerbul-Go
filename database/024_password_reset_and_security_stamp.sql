-- Password reset tokens + per-user security stamp (roadmap §3.1 and §3.3).
-- Backward compatible and idempotent: safe to run more than once.
-- Apply to an isolated integration database first. Operational deployment is
-- a separate, deliberate step.
--
-- Deployment note: the application embeds Users.SecurityStamp in every JWT and
-- rejects tokens whose stamp no longer matches. Apply this migration BEFORE
-- deploying the code that reads it. Sessions issued before the deploy carry no
-- stamp and are rejected once, so users sign in again.
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.Users', N'SecurityStamp') IS NULL
    ALTER TABLE dbo.Users ADD SecurityStamp UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT DF_Users_SecurityStamp DEFAULT NEWID();
GO

-- Only the SHA-256 hash of the emailed token is stored. The token itself and
-- the reset URL never reach the database (the outbox keeps the URL encrypted).
IF OBJECT_ID(N'dbo.PasswordResetTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PasswordResetTokens (
        Id            BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PasswordResetTokens PRIMARY KEY,
        UserId        INT           NOT NULL CONSTRAINT FK_PasswordResetTokens_Users REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        TokenHash     BINARY(32)    NOT NULL,
        IssuedAtUtc   DATETIME2(3)  NOT NULL CONSTRAINT DF_PasswordResetTokens_IssuedAt DEFAULT SYSUTCDATETIME(),
        ExpiresAtUtc  DATETIME2(3)  NOT NULL,
        ConsumedAtUtc DATETIME2(3)  NULL,
        IssuedByIp    NVARCHAR(45)  NULL,
        CONSTRAINT UX_PasswordResetTokens_TokenHash UNIQUE (TokenHash),
        CONSTRAINT CK_PasswordResetTokens_Expiry CHECK (ExpiresAtUtc > IssuedAtUtc)
    );
    CREATE INDEX IX_PasswordResetTokens_User ON dbo.PasswordResetTokens(UserId, IssuedAtUtc DESC);
END
GO
