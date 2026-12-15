-- Apply to an isolated integration database first. Operational deployment is separate.
IF COL_LENGTH('dbo.BusinessViews', 'AnonymousViewerKey') IS NULL
    ALTER TABLE dbo.BusinessViews ADD AnonymousViewerKey VARBINARY(32) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.BusinessViews') AND name = 'IX_BusinessViews_Dedup')
    CREATE INDEX IX_BusinessViews_Dedup ON dbo.BusinessViews(BusinessId, ViewerId, AnonymousViewerKey, ViewedAt DESC);
GO
