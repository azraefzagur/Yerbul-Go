-- Nullable targets need separate filtered indexes. SQL Server UNIQUE constraints
-- otherwise permit only one NULL target per user.
IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_Fav_Business' AND parent_object_id = OBJECT_ID('dbo.Favorites'))
    ALTER TABLE dbo.Favorites DROP CONSTRAINT UQ_Fav_Business;

IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_Fav_Campaign' AND parent_object_id = OBJECT_ID('dbo.Favorites'))
    ALTER TABLE dbo.Favorites DROP CONSTRAINT UQ_Fav_Campaign;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Fav_Business' AND object_id = OBJECT_ID('dbo.Favorites'))
    CREATE UNIQUE INDEX UX_Fav_Business ON dbo.Favorites(UserId, BusinessId) WHERE BusinessId IS NOT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Fav_Campaign' AND object_id = OBJECT_ID('dbo.Favorites'))
    CREATE UNIQUE INDEX UX_Fav_Campaign ON dbo.Favorites(UserId, CampaignId) WHERE CampaignId IS NOT NULL;
