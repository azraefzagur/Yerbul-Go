SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

UPDATE Businesses SET Name = N'Migros Jet' WHERE Id = (SELECT TOP 1 Id FROM Businesses WHERE CategoryId = (SELECT Id FROM Categories WHERE Name = 'Market'));
UPDATE Businesses SET Name = N'Denizatı Kafe', Description = N'Sahil kenarında nezih bir kafe' WHERE Id = (SELECT TOP 1 Id FROM Businesses WHERE CategoryId = (SELECT Id FROM Categories WHERE Name = 'Kafe'));
UPDATE Businesses SET Name = N'Bizim Dönerci', Description = N'Odun ateşinde döner' WHERE Id = (SELECT TOP 1 Id FROM Businesses WHERE CategoryId = (SELECT Id FROM Categories WHERE Name = 'Restoran'));
UPDATE Businesses SET Name = N'Merkez Eczanesi', Description = N'Nöbetçi Eczane' WHERE Id = (SELECT TOP 1 Id FROM Businesses WHERE CategoryId = (SELECT Id FROM Categories WHERE Name = 'Eczane'));

UPDATE Campaigns SET 
    Title = N'Seçili ürünlerde hafta sonuna özel %20 İndirim', 
    Description = N'Tüm temel gıda ürünlerinde geçerli indirim.', 
    Conditions = N'Sadece hafta sonu' 
WHERE BusinessId = (SELECT TOP 1 Id FROM Businesses WHERE CategoryId = (SELECT Id FROM Categories WHERE Name = 'Market'));

UPDATE Campaigns SET 
    Title = N'Öğle Menüsü Fırsatı 2 Al 1 Öde', 
    Description = N'Hafta içi 12:00 - 14:00 arası tüm porsiyon dönerlerde.', 
    Conditions = N'Sadece paket serviste' 
WHERE BusinessId = (SELECT TOP 1 Id FROM Businesses WHERE CategoryId = (SELECT Id FROM Categories WHERE Name = 'Restoran'));

UPDATE Campaigns SET 
    Title = N'Kahve + Tatlı Menüsü 99 TL', 
    Description = N'Filtre kahve ve günün tatlısı.', 
    Conditions = N'Stoklarla sınırlıdır' 
WHERE BusinessId = (SELECT TOP 1 Id FROM Businesses WHERE CategoryId = (SELECT Id FROM Categories WHERE Name = 'Kafe'));

UPDATE Campaigns SET 
    Title = N'Güneş Kremlerinde Net %30 İndirim', 
    Description = N'Seçili dermokozmetik güneş kremlerinde geçerli.', 
    Conditions = N'Stoklarla sınırlıdır' 
WHERE BusinessId = (SELECT TOP 1 Id FROM Businesses WHERE CategoryId = (SELECT Id FROM Categories WHERE Name = 'Eczane'));
GO
