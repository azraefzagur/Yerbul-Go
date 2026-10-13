SET QUOTED_IDENTIFIER ON;
GO

-- Add a UNIQUE constraint/index on OwnerUserId to strictly enforce 1 User = 1 Business rule

IF EXISTS (
    SELECT * 
    FROM sys.indexes 
    WHERE name = 'IX_Businesses_Owner' 
    AND object_id = OBJECT_ID('Businesses')
)
BEGIN
    DROP INDEX IX_Businesses_Owner ON Businesses;
END
GO

IF NOT EXISTS (
    SELECT * 
    FROM sys.indexes 
    WHERE name = 'UX_Businesses_OwnerUserId' 
    AND object_id = OBJECT_ID('Businesses')
)
BEGIN
    CREATE UNIQUE INDEX UX_Businesses_OwnerUserId ON Businesses(OwnerUserId);
END
GO
