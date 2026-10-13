CREATE TABLE UserBusinessVisits (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    BusinessId INT NOT NULL,
    VisitedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_UserBusinessVisits_User FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    CONSTRAINT FK_UserBusinessVisits_Business FOREIGN KEY (BusinessId) REFERENCES Businesses(Id) ON DELETE CASCADE
);

CREATE INDEX IX_UserBusinessVisits_UserId ON UserBusinessVisits(UserId);
CREATE INDEX IX_UserBusinessVisits_BusinessId ON UserBusinessVisits(BusinessId);
