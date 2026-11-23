-- YERBUL VERİTABANI ŞEMASI (v2)
-- Tüm tabloların oluşturulma scripti

CREATE TABLE Users (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    Email           NVARCHAR(256)  NOT NULL UNIQUE,
    PasswordHash    NVARCHAR(512)  NOT NULL,
    Role            NVARCHAR(20)   NOT NULL DEFAULT 'user',
    PreferredLang   NVARCHAR(5)    NOT NULL DEFAULT 'tr',
    EmailConfirmed  BIT            NOT NULL DEFAULT 0,
    IsActive        BIT            NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT CK_Users_Role CHECK (Role IN ('user','business_owner','admin'))
);
CREATE INDEX IX_Users_Email ON Users(Email);
CREATE INDEX IX_Users_Role  ON Users(Role);

CREATE TABLE Profiles (
    Id                   INT IDENTITY(1,1) PRIMARY KEY,
    UserId               INT            NOT NULL UNIQUE REFERENCES Users(Id) ON DELETE CASCADE,
    MembershipNumber     INT            NOT NULL,
    AccountType          NVARCHAR(20)   NOT NULL DEFAULT 'individual',
    FullName             NVARCHAR(200),
    Phone                NVARCHAR(20),
    City                 NVARCHAR(100),
    District             NVARCHAR(100),
    TaxNumber            NVARCHAR(20),
    TaxOffice            NVARCHAR(100),
    TaxCity              NVARCHAR(100),
    TcKimlikNo           NVARCHAR(11),
    BusinessType         NVARCHAR(50),
    Preferences          NVARCHAR(MAX),
    CreatedAt            DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt            DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);
CREATE SEQUENCE seq_MembershipNumber START WITH 1000 INCREMENT BY 1;
CREATE UNIQUE INDEX IX_Profiles_Phone      ON Profiles(Phone) WHERE Phone IS NOT NULL AND Phone <> '';
CREATE UNIQUE INDEX IX_Profiles_TcKimlikNo ON Profiles(TcKimlikNo) WHERE TcKimlikNo IS NOT NULL AND TcKimlikNo <> '';
CREATE UNIQUE INDEX IX_Profiles_Membership ON Profiles(MembershipNumber);

CREATE TABLE Languages (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    Code      NVARCHAR(5)   NOT NULL UNIQUE,
    Name      NVARCHAR(100) NOT NULL,
    NativeName NVARCHAR(100) NOT NULL,
    IsActive  BIT           NOT NULL DEFAULT 1,
    IsDefault BIT           NOT NULL DEFAULT 0,
    SortOrder INT           NOT NULL DEFAULT 0,
    CreatedAt DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE UITranslations (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    LanguageCode NVARCHAR(5)   NOT NULL REFERENCES Languages(Code),
    TransKey     NVARCHAR(200) NOT NULL,
    TransValue   NVARCHAR(MAX) NOT NULL,
    CreatedAt    DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt    DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_UITranslations UNIQUE (LanguageCode, TransKey)
);
CREATE INDEX IX_UITranslations_Lang ON UITranslations(LanguageCode);

CREATE TABLE ContentTranslations (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    EntityType    NVARCHAR(50)  NOT NULL,
    EntityId      INT           NOT NULL,
    FieldName     NVARCHAR(100) NOT NULL,
    LanguageCode  NVARCHAR(5)   NOT NULL REFERENCES Languages(Code),
    OriginalLang  NVARCHAR(5)   NOT NULL,
    TranslatedText NVARCHAR(MAX) NOT NULL,
    IsAutoTranslated BIT        NOT NULL DEFAULT 1,
    CreatedAt     DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt     DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_ContentTranslations UNIQUE (EntityType, EntityId, FieldName, LanguageCode)
);
CREATE INDEX IX_ContentTrans_Entity ON ContentTranslations(EntityType, EntityId);
CREATE INDEX IX_ContentTrans_Lang   ON ContentTranslations(LanguageCode);

CREATE TABLE TranslationQueue (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    EntityType      NVARCHAR(50)  NOT NULL,
    EntityId        INT           NOT NULL,
    FieldName       NVARCHAR(100) NOT NULL,
    SourceLang      NVARCHAR(5)   NOT NULL,
    TargetLang      NVARCHAR(5)   NOT NULL REFERENCES Languages(Code),
    SourceText      NVARCHAR(MAX) NOT NULL,
    Status          NVARCHAR(20)  NOT NULL DEFAULT 'pending',
    RetryCount      INT           NOT NULL DEFAULT 0,
    ErrorMessage    NVARCHAR(500),
    CreatedAt       DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    ProcessedAt     DATETIME2
);
CREATE INDEX IX_TransQueue_Status ON TranslationQueue(Status);
CREATE INDEX IX_TransQueue_Entity ON TranslationQueue(EntityType, EntityId);

CREATE TABLE Categories (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    ParentId  INT           NULL REFERENCES Categories(Id),
    Name      NVARCHAR(200) NOT NULL,
    Slug      NVARCHAR(200) NOT NULL UNIQUE,
    Image     NVARCHAR(500),
    MapIcon   NVARCHAR(50),
    SortOrder INT           NOT NULL DEFAULT 0,
    IsActive  BIT           NOT NULL DEFAULT 1,
    CreatedAt DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_Categories_Parent ON Categories(ParentId);

CREATE TABLE QuickCategories (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    Name      NVARCHAR(100) NOT NULL,
    Icon      NVARCHAR(50)  NOT NULL DEFAULT 'Tag',
    Slug      NVARCHAR(100) NOT NULL UNIQUE,
    SortOrder INT           NOT NULL DEFAULT 0,
    IsActive  BIT           NOT NULL DEFAULT 1,
    CreatedAt DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE CategoryPricing (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    CategoryId   INT       NOT NULL UNIQUE REFERENCES Categories(Id) ON DELETE CASCADE,
    DailyPrice   INT       NOT NULL DEFAULT 10,
    MonthlyPrice INT       NOT NULL DEFAULT 200,
    YearlyPrice  INT       NOT NULL DEFAULT 2000,
    CreatedAt    DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt    DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE Cities (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    Name      NVARCHAR(100) NOT NULL UNIQUE,
    SortOrder INT           NOT NULL DEFAULT 0,
    CreatedAt DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE Districts (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    CityId    INT           NOT NULL REFERENCES Cities(Id) ON DELETE CASCADE,
    Name      NVARCHAR(100) NOT NULL,
    CreatedAt DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Districts UNIQUE (CityId, Name)
);
CREATE INDEX IX_Districts_City ON Districts(CityId);

CREATE TABLE Neighborhoods (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    DistrictId INT           NOT NULL REFERENCES Districts(Id) ON DELETE CASCADE,
    Name       NVARCHAR(100) NOT NULL,
    CreatedAt  DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Neighborhoods UNIQUE (DistrictId, Name)
);
CREATE INDEX IX_Neighborhoods_District ON Neighborhoods(DistrictId);

CREATE TABLE Businesses (
    Id                    INT IDENTITY(1,1) PRIMARY KEY,
    OwnerUserId           INT            NOT NULL REFERENCES Users(Id),
    CategoryId            INT            NULL REFERENCES Categories(Id),
    Name                  NVARCHAR(300)  NOT NULL,
    Description           NVARCHAR(MAX),
    OriginalLang          NVARCHAR(5)    NOT NULL DEFAULT 'tr',
    Phone                 NVARCHAR(20),
    Address               NVARCHAR(500),
    CityId                INT            NULL REFERENCES Cities(Id),
    DistrictId            INT            NULL REFERENCES Districts(Id),
    NeighborhoodId        INT            NULL REFERENCES Neighborhoods(Id),
    OpenTime              TIME,
    CloseTime             TIME,
    WorkingDays           NVARCHAR(200)  DEFAULT 'Pzt,Sal,Çar,Per,Cum,Cmt',
    Website               NVARCHAR(300),
    Instagram             NVARCHAR(200),
    Facebook              NVARCHAR(200),
    Twitter               NVARCHAR(200),
    VideoUrl              NVARCHAR(500),
    Services              NVARCHAR(MAX),
    Amenities             NVARCHAR(MAX),
    PriceRange            NVARCHAR(20),
    LogoPath              NVARCHAR(500),
    CoverImagePath        NVARCHAR(500),
    IsApproved            BIT            NOT NULL DEFAULT 0,
    RejectionReason       NVARCHAR(MAX),
    IsActive              BIT            NOT NULL DEFAULT 1,
    IsFeatured            BIT            NOT NULL DEFAULT 0,
    FeaturedUntil         DATETIME2,
    CategoryFeaturedUntil DATETIME2,
    SubscriptionPlan      NVARCHAR(20),
    SubscriptionEndDate   DATETIME2,
    CreatedAt             DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt             DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_Businesses_Owner      ON Businesses(OwnerUserId);
CREATE INDEX IX_Businesses_Category   ON Businesses(CategoryId);
CREATE INDEX IX_Businesses_City       ON Businesses(CityId);
CREATE INDEX IX_Businesses_District   ON Businesses(DistrictId);
CREATE INDEX IX_Businesses_IsApproved ON Businesses(IsApproved);
CREATE INDEX IX_Businesses_IsFeatured ON Businesses(IsFeatured) WHERE IsFeatured = 1;
CREATE INDEX IX_Businesses_Active     ON Businesses(IsActive, IsApproved);

CREATE TABLE BusinessGallery (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    BusinessId INT           NOT NULL REFERENCES Businesses(Id) ON DELETE CASCADE,
    Path       NVARCHAR(500) NOT NULL,
    Category   NVARCHAR(50)  NOT NULL DEFAULT 'general',
    SortOrder  INT           NOT NULL DEFAULT 0,
    CreatedAt  DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_BusinessGallery_Biz ON BusinessGallery(BusinessId);
CREATE INDEX IX_BusinessGallery_Cat ON BusinessGallery(BusinessId, Category);

CREATE TABLE BusinessViews (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    BusinessId INT       NOT NULL REFERENCES Businesses(Id) ON DELETE CASCADE,
    ViewerId   INT       NULL REFERENCES Users(Id),
    ViewedAt   DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_BusinessViews_Biz  ON BusinessViews(BusinessId);
CREATE INDEX IX_BusinessViews_Date ON BusinessViews(ViewedAt);

CREATE TABLE Campaigns (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    BusinessId    INT            NOT NULL REFERENCES Businesses(Id) ON DELETE CASCADE,
    Title         NVARCHAR(300)  NOT NULL,
    Description   NVARCHAR(MAX),
    Conditions    NVARCHAR(MAX),
    OriginalLang  NVARCHAR(5)    NOT NULL DEFAULT 'tr',
    FixedPrice    INT,
    StartDate     DATE           NOT NULL,
    EndDate       DATE           NOT NULL,
    StartTime     NVARCHAR(5)    DEFAULT '00:00',
    EndTime       NVARCHAR(5)    DEFAULT '23:59',
    Status        NVARCHAR(30)   NOT NULL DEFAULT 'draft',
    IsFeatured    BIT            NOT NULL DEFAULT 0,
    FeaturedUntil DATETIME2,
    CreatedAt     DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt     DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_Campaigns_Business ON Campaigns(BusinessId);
CREATE INDEX IX_Campaigns_Status   ON Campaigns(Status);
CREATE INDEX IX_Campaigns_Dates    ON Campaigns(StartDate, EndDate);

CREATE TABLE CampaignImages (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    CampaignId INT           NOT NULL REFERENCES Campaigns(Id) ON DELETE CASCADE,
    Path       NVARCHAR(500) NOT NULL,
    CreatedAt  DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_CampaignImages_Campaign ON CampaignImages(CampaignId);

CREATE TABLE CampaignViews (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    CampaignId INT       NOT NULL REFERENCES Campaigns(Id) ON DELETE CASCADE,
    ViewerId   INT       NULL REFERENCES Users(Id),
    ViewedAt   DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_CampaignViews_Campaign ON CampaignViews(CampaignId);

CREATE TABLE Reviews (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    UserId       INT            NOT NULL REFERENCES Users(Id),
    BusinessId   INT            NOT NULL REFERENCES Businesses(Id) ON DELETE CASCADE,
    Comment      NVARCHAR(MAX)  NOT NULL,
    OriginalLang NVARCHAR(5)    NOT NULL DEFAULT 'tr',
    IsApproved   BIT            NOT NULL DEFAULT 0,
    CreatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Reviews_UserBusiness UNIQUE (UserId, BusinessId)
);
CREATE INDEX IX_Reviews_Business ON Reviews(BusinessId);
CREATE INDEX IX_Reviews_User     ON Reviews(UserId);
CREATE INDEX IX_Reviews_Approved ON Reviews(BusinessId, IsApproved);

CREATE TABLE ReviewSentimentAnalysis (
    Id                INT IDENTITY(1,1) PRIMARY KEY,
    ReviewId          INT            NOT NULL UNIQUE REFERENCES Reviews(Id) ON DELETE CASCADE,
    OverallSentiment  NVARCHAR(20)   NOT NULL,
    SentimentScore    DECIMAL(3,2)   NOT NULL,
    ServiceScore      DECIMAL(4,2),
    CleanlinessScore  DECIMAL(4,2),
    PriceScore        DECIMAL(4,2),
    AmbianceScore     DECIMAL(4,2),
    FoodScore         DECIMAL(4,2),
    AISummary         NVARCHAR(500),
    RawAIResponse     NVARCHAR(MAX),
    AnalyzedAt        DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    AIModelVersion    NVARCHAR(50)
);
CREATE INDEX IX_ReviewSentiment_Review ON ReviewSentimentAnalysis(ReviewId);

CREATE TABLE BusinessAIScores (
    Id                   INT IDENTITY(1,1) PRIMARY KEY,
    BusinessId           INT           NOT NULL UNIQUE REFERENCES Businesses(Id) ON DELETE CASCADE,
    TotalReviewCount     INT           NOT NULL DEFAULT 0,
    AnalyzedReviewCount  INT           NOT NULL DEFAULT 0,
    OverallAIScore       DECIMAL(4,2)  NULL,
    AvgServiceScore      DECIMAL(4,2)  NULL,
    AvgCleanlinessScore  DECIMAL(4,2)  NULL,
    AvgPriceScore        DECIMAL(4,2)  NULL,
    AvgAmbianceScore     DECIMAL(4,2)  NULL,
    AvgFoodScore         DECIMAL(4,2)  NULL,
    PositiveCount        INT           NOT NULL DEFAULT 0,
    NeutralCount         INT           NOT NULL DEFAULT 0,
    NegativeCount        INT           NOT NULL DEFAULT 0,
    AIProfileSummary     NVARCHAR(MAX),
    LastCalculatedAt     DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    AIModelVersion       NVARCHAR(50)
);
CREATE INDEX IX_BusinessAIScores_Score ON BusinessAIScores(OverallAIScore DESC) WHERE OverallAIScore IS NOT NULL;

CREATE TABLE AIConversations (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    UserId       INT            NOT NULL REFERENCES Users(Id),
    Title        NVARCHAR(200),
    LanguageCode NVARCHAR(5)    NOT NULL DEFAULT 'tr',
    CreatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_AIConv_User ON AIConversations(UserId);

CREATE TABLE AIMessages (
    Id               INT IDENTITY(1,1) PRIMARY KEY,
    ConversationId   INT            NOT NULL REFERENCES AIConversations(Id) ON DELETE CASCADE,
    Role             NVARCHAR(10)   NOT NULL,
    Content          NVARCHAR(MAX)  NOT NULL,
    CreatedAt        DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_AIMsg_Conv ON AIMessages(ConversationId);

CREATE TABLE AIRecommendations (
    Id               INT IDENTITY(1,1) PRIMARY KEY,
    ConversationId   INT       NOT NULL REFERENCES AIConversations(Id) ON DELETE CASCADE,
    BusinessId       INT       NOT NULL REFERENCES Businesses(Id),
    Rank             INT       NOT NULL,
    ReasonSummary    NVARCHAR(500),
    WasClicked       BIT       NOT NULL DEFAULT 0,
    CreatedAt        DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_AIRec_Conv     ON AIRecommendations(ConversationId);
CREATE INDEX IX_AIRec_Business ON AIRecommendations(BusinessId);

CREATE TABLE Favorites (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    UserId     INT       NOT NULL REFERENCES Users(Id),
    BusinessId INT       NULL REFERENCES Businesses(Id),
    CampaignId INT       NULL REFERENCES Campaigns(Id),
    CreatedAt  DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT CK_Favorites_OneTarget CHECK ((BusinessId IS NOT NULL AND CampaignId IS NULL) OR (BusinessId IS NULL AND CampaignId IS NOT NULL))
);
CREATE INDEX IX_Fav_User ON Favorites(UserId);
CREATE UNIQUE INDEX UX_Fav_Business ON Favorites(UserId, BusinessId) WHERE BusinessId IS NOT NULL;
CREATE UNIQUE INDEX UX_Fav_Campaign ON Favorites(UserId, CampaignId) WHERE CampaignId IS NOT NULL;

CREATE TABLE Notifications (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    UserId     INT           NOT NULL REFERENCES Users(Id),
    Title      NVARCHAR(200) NOT NULL,
    Message    NVARCHAR(MAX) NOT NULL,
    Type       NVARCHAR(50)  NOT NULL DEFAULT 'campaign',
    CampaignId INT           NULL REFERENCES Campaigns(Id),
    BusinessId INT           NULL REFERENCES Businesses(Id),
    IsRead     BIT           NOT NULL DEFAULT 0,
    CreatedAt  DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_Notif_User     ON Notifications(UserId);
CREATE INDEX IX_Notif_UserRead ON Notifications(UserId, IsRead);

CREATE TABLE Payments (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    UserId      INT           NOT NULL REFERENCES Users(Id),
    Kind        NVARCHAR(30)  NOT NULL,
    AmountCents INT           NOT NULL,
    Currency    NVARCHAR(3)   NOT NULL DEFAULT 'TRY',
    Provider    NVARCHAR(30),
    ProviderRef NVARCHAR(200),
    Status      NVARCHAR(20)  NOT NULL DEFAULT 'pending',
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_Payments_User   ON Payments(UserId);
CREATE INDEX IX_Payments_Status ON Payments(Status);

CREATE TABLE PopupAds (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    Title           NVARCHAR(200) NOT NULL,
    ImagePath       NVARCHAR(500),
    VideoPath       NVARCHAR(500),
    LinkUrl         NVARCHAR(500),
    TargetPages     NVARCHAR(200) NOT NULL DEFAULT 'home',
    TargetAudience  NVARCHAR(30)  NOT NULL DEFAULT 'all',
    IsActive        BIT           NOT NULL DEFAULT 1,
    StartDate       DATETIME2,
    EndDate         DATETIME2,
    SortOrder       INT           NOT NULL DEFAULT 0,
    ImpressionCount INT           NOT NULL DEFAULT 0,
    ClickCount      INT           NOT NULL DEFAULT 0,
    CreatedAt       DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);
CREATE INDEX IX_PopupAds_Active ON PopupAds(IsActive, StartDate, EndDate);

CREATE TABLE SiteSettings (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    [Key]       NVARCHAR(100) NOT NULL UNIQUE,
    Value       NVARCHAR(MAX) NOT NULL,
    Description NVARCHAR(300),
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE CampaignSettings (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    [Key]       NVARCHAR(100) NOT NULL UNIQUE,
    Value       NVARCHAR(200) NOT NULL,
    Description NVARCHAR(300),
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE FooterPages (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    Title        NVARCHAR(200)  NOT NULL,
    Slug         NVARCHAR(200)  NOT NULL UNIQUE,
    Content      NVARCHAR(MAX)  NOT NULL DEFAULT '',
    OriginalLang NVARCHAR(5)    NOT NULL DEFAULT 'tr',
    Section      NVARCHAR(50)   NOT NULL DEFAULT 'general',
    SortOrder    INT            NOT NULL DEFAULT 0,
    IsActive     BIT            NOT NULL DEFAULT 1,
    CreatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE HelpArticles (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    Title        NVARCHAR(300)  NOT NULL,
    Content      NVARCHAR(MAX)  NOT NULL DEFAULT '',
    OriginalLang NVARCHAR(5)    NOT NULL DEFAULT 'tr',
    ImagePath    NVARCHAR(500),
    SortOrder    INT            NOT NULL DEFAULT 0,
    IsActive     BIT            NOT NULL DEFAULT 1,
    CreatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt    DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);
