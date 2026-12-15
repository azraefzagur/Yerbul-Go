-- Personal routes retain stop names if a business is later removed.
IF OBJECT_ID('dbo.SavedRoutes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SavedRoutes (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId INT NOT NULL REFERENCES dbo.Users(Id),
        Name NVARCHAR(100) NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_SavedRoutes_User_Updated ON dbo.SavedRoutes(UserId, UpdatedAt DESC);
END;

IF OBJECT_ID('dbo.SavedRouteStops', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SavedRouteStops (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        RouteId INT NOT NULL REFERENCES dbo.SavedRoutes(Id) ON DELETE CASCADE,
        BusinessId INT NOT NULL,
        BusinessNameSnapshot NVARCHAR(300) NOT NULL,
        SortOrder INT NOT NULL,
        CONSTRAINT UQ_SavedRouteStops_Order UNIQUE (RouteId, SortOrder),
        CONSTRAINT UQ_SavedRouteStops_Business UNIQUE (RouteId, BusinessId)
    );
    CREATE INDEX IX_SavedRouteStops_Route ON dbo.SavedRouteStops(RouteId, SortOrder);
END;
