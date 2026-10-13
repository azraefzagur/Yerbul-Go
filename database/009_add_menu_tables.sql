CREATE TABLE MenuCategories (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    BusinessId INT NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    ImageUrl NVARCHAR(255) NULL,
    SortOrder INT DEFAULT 0,
    IsActive BIT DEFAULT 1,
    CreatedAt DATETIME DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME DEFAULT GETUTCDATE(),
    CONSTRAINT FK_MenuCategories_Businesses FOREIGN KEY (BusinessId) REFERENCES Businesses(Id) ON DELETE CASCADE,
    CONSTRAINT UQ_MenuCategories_Business_Name UNIQUE (BusinessId, Name)
);

CREATE TABLE MenuItems (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    BusinessId INT NOT NULL,
    CategoryId INT NOT NULL,
    Name NVARCHAR(150) NOT NULL,
    Description NVARCHAR(500) NULL,
    Price DECIMAL(18,2) NOT NULL,
    ImageUrl NVARCHAR(255) NULL,
    IsActive BIT DEFAULT 1,
    SortOrder INT DEFAULT 0,
    CreatedAt DATETIME DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME DEFAULT GETUTCDATE(),
    CONSTRAINT FK_MenuItems_Businesses FOREIGN KEY (BusinessId) REFERENCES Businesses(Id) ON DELETE CASCADE,
    CONSTRAINT FK_MenuItems_MenuCategories FOREIGN KEY (CategoryId) REFERENCES MenuCategories(Id) ON DELETE NO ACTION
);

CREATE TABLE MenuSources (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    BusinessId INT NOT NULL,
    Type NVARCHAR(50) NOT NULL,
    SourceUrl NVARCHAR(MAX) NULL,
    FilePath NVARCHAR(MAX) NULL,
    OriginalFileName NVARCHAR(255) NULL,
    Status NVARCHAR(50) DEFAULT 'pending',
    CreatedAt DATETIME DEFAULT GETUTCDATE(),
    CONSTRAINT FK_MenuSources_Businesses FOREIGN KEY (BusinessId) REFERENCES Businesses(Id) ON DELETE CASCADE
);

CREATE INDEX IX_MenuCategories_BusinessId ON MenuCategories(BusinessId);
CREATE INDEX IX_MenuItems_BusinessId ON MenuItems(BusinessId);
CREATE INDEX IX_MenuItems_CategoryId ON MenuItems(CategoryId);
CREATE INDEX IX_MenuItems_BusinessId_CreatedAt ON MenuItems(BusinessId, CreatedAt DESC);
CREATE INDEX IX_MenuSources_BusinessId ON MenuSources(BusinessId);
