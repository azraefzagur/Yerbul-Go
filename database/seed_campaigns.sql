SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- Insert Businesses if empty
IF NOT EXISTS (SELECT 1 FROM Businesses)
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Latitude, Longitude, CreatedAt, UpdatedAt)
    VALUES 
    (2, 1, 'Migros Jet', 'Süpermarket zinciri', 41.0425, 29.0015, GETUTCDATE(), GETUTCDATE()),
    (2, 2, 'Denizatı Kafe', 'Sahil kenarında nezih bir kafe', 41.0435, 29.0025, GETUTCDATE(), GETUTCDATE()),
    (2, 1, 'Bizim Dönerci', 'Odun ateşinde döner', 41.0445, 29.0035, GETUTCDATE(), GETUTCDATE()),
    (2, 4, 'Merkez Eczanesi', 'Nöbetçi Eczane', 41.0455, 29.0045, GETUTCDATE(), GETUTCDATE());
END
GO

DECLARE @MigrosId INT = (SELECT TOP 1 Id FROM Businesses WHERE Name = 'Migros Jet');
DECLARE @KafeId INT = (SELECT TOP 1 Id FROM Businesses WHERE Name = 'Denizatı Kafe');
DECLARE @RestoranId INT = (SELECT TOP 1 Id FROM Businesses WHERE Name = 'Bizim Dönerci');
DECLARE @EczaneId INT = (SELECT TOP 1 Id FROM Businesses WHERE Name = 'Merkez Eczanesi');

-- Insert Campaigns if not exists
IF NOT EXISTS (SELECT 1 FROM Campaigns)
BEGIN
    INSERT INTO Campaigns (BusinessId, Title, Description, Conditions, StartDate, EndDate, Status, IsFeatured)
    VALUES
    (@MigrosId, 'Seçili ürünlerde hafta sonuna özel %20 İndirim', 'Tüm temel gıda ürünlerinde geçerli indirim.', 'Sadece hafta sonu', GETUTCDATE(), DATEADD(day, 2, GETUTCDATE()), 'published', 1),
    (@RestoranId, 'Öğle Menüsü Fırsatı 2 Al 1 Öde', 'Hafta içi 12:00 - 14:00 arası tüm porsiyon dönerlerde.', 'Sadece paket serviste', GETUTCDATE(), DATEADD(hour, 5, GETUTCDATE()), 'published', 1),
    (@KafeId, 'Kahve + Tatlı Menüsü 99 TL', 'Filtre kahve ve günün tatlısı.', 'Stoklarla sınırlıdır', GETUTCDATE(), DATEADD(day, 5, GETUTCDATE()), 'published', 0),
    (@EczaneId, 'Güneş Kremlerinde Net %30 İndirim', 'Seçili dermokozmetik güneş kremlerinde geçerli.', 'Stoklarla sınırlıdır', GETUTCDATE(), DATEADD(day, 10, GETUTCDATE()), 'published', 0);
END
GO
