SET QUOTED_IDENTIFIER ON;
GO

-- Add new columns to MenuSources
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('MenuSources') AND name = 'ProcessedAt')
BEGIN
    ALTER TABLE MenuSources ADD 
        ProcessedAt DATETIME NULL,
        ProcessingError NVARCHAR(MAX) NULL,
        ExtractedDataJson NVARCHAR(MAX) NULL,
        DetectedCategoryCount INT DEFAULT 0,
        DetectedItemCount INT DEFAULT 0,
        UpdatedAt DATETIME DEFAULT GETUTCDATE();
END
GO

-- Create MenuSourceFiles table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'MenuSourceFiles')
BEGIN
    CREATE TABLE MenuSourceFiles (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        SourceId INT NOT NULL,
        FilePath NVARCHAR(MAX) NOT NULL,
        OriginalFileName NVARCHAR(255) NULL,
        CONSTRAINT FK_MenuSourceFiles_MenuSources FOREIGN KEY (SourceId) REFERENCES MenuSources(Id) ON DELETE CASCADE
    );
    
    CREATE INDEX IX_MenuSourceFiles_SourceId ON MenuSourceFiles(SourceId);
END
GO
