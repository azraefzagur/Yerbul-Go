-- Runs against the database you connect to (sqlcmd -d / SSMS); no USE on purpose.
SET QUOTED_IDENTIFIER ON;

-- 1. Insert Demo Businesses

IF NOT EXISTS (SELECT 1 FROM Users WHERE Role = 'business_owner')
BEGIN
    INSERT INTO Users (Email, PasswordHash, Role, IsActive, EmailConfirmed)
    VALUES ('demo_owner@yerbul.com', 'dummy_hash', 'business_owner', 1, 1);
END


-- Market (Category 7)
IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'A101 Plus Beşiktaş')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Market')), N'A101 Plus Beşiktaş', N'Geniş ürün yelpazesiyle hizmetinizdeyiz.', N'Beşiktaş Meydan No: 12', N'09:00', N'21:00', N'https://images.unsplash.com/photo-1578916171728-46686eac8d58?auto=format&fit=crop&w=800&q=80', 41.0430, 29.0010, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Şok Market Dikilitaş')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Market')), N'Şok Market Dikilitaş', N'Uygun fiyatlı taze ürünler.', N'Dikilitaş Mah. No: 4', N'08:30', N'21:30', N'https://images.unsplash.com/photo-1578916171728-46686eac8d58?auto=format&fit=crop&w=800&q=80', 41.0450, 29.0030, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Macrocenter Nişantaşı')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Market')), N'Macrocenter Nişantaşı', N'Gurme ve dünya mutfağından seçkin lezzetler.', N'Valikonağı Cad. No: 50', N'10:00', N'22:00', N'https://images.unsplash.com/photo-1578916171728-46686eac8d58?auto=format&fit=crop&w=800&q=80', 41.0500, 28.9950, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'CarrefourSA Mini Abbasağa')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Market')), N'CarrefourSA Mini Abbasağa', N'Günlük ihtiyaçlarınız için hep yanınızda.', N'Abbasağa Parkı Karşısı', N'08:00', N'22:00', N'https://images.unsplash.com/photo-1578916171728-46686eac8d58?auto=format&fit=crop&w=800&q=80', 41.0460, 29.0060, 1, 1);
END

-- Kafe (Category 2)
IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'EspressoLab Beşiktaş')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Kafe', 'Kafeler')), N'EspressoLab Beşiktaş', N'Taze kavrulmuş kahveler ve rahat çalışma ortamı.', N'Barbaros Bulvarı', N'07:30', N'23:30', N'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=800&q=80', 41.0435, 29.0065, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Starbucks Çarşı')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Kafe', 'Kafeler')), N'Starbucks Çarşı', N'Klasikleşen lezzetler.', N'Beşiktaş Çarşı İçi', N'08:00', N'23:00', N'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=800&q=80', 41.0415, 29.0005, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Kronotrop Nişantaşı')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Kafe', 'Kafeler')), N'Kronotrop Nişantaşı', N'Nitelikli kahve deneyimi.', N'Teşvikiye Mah.', N'08:00', N'22:00', N'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=800&q=80', 41.0490, 28.9955, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Moc Coffee Teşvikiye')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Kafe', 'Kafeler')), N'Moc Coffee Teşvikiye', N'Avustralya usulü kavurma kahve.', N'Teşvikiye Cad.', N'09:00', N'22:00', N'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=800&q=80', 41.0510, 28.9940, 1, 1);
END

-- Restoran (Category 1)
IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Nusr-Et Burger Nişantaşı')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Restoran', 'Restoranlar')), N'Nusr-Et Burger Nişantaşı', N'Efsanevi burgerler.', N'Abdi İpekçi Cad.', N'11:00', N'23:00', N'https://images.unsplash.com/photo-1517248135467-4c7edcad34c4?auto=format&fit=crop&w=800&q=80', 41.0520, 28.9930, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Balkan Lokantası Beşiktaş')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Restoran', 'Restoranlar')), N'Balkan Lokantası Beşiktaş', N'Geleneksel ev yemekleri, uygun fiyat.', N'Akmaz Çeşme Sokak', N'10:00', N'21:00', N'https://images.unsplash.com/photo-1517248135467-4c7edcad34c4?auto=format&fit=crop&w=800&q=80', 41.0425, 29.0015, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Midye Ahmet Çarşı')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Restoran', 'Restoranlar')), N'Midye Ahmet Çarşı', N'Kokoreç ve midyenin adresi.', N'Çarşı İçi', N'11:00', N'04:00', N'https://images.unsplash.com/photo-1517248135467-4c7edcad34c4?auto=format&fit=crop&w=800&q=80', 41.0410, 29.0000, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Karadeniz Döner Asım Usta')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Restoran', 'Restoranlar')), N'Karadeniz Döner Asım Usta', N'Meşhur Beşiktaş dönercisi.', N'Mumcu Bakkal Sk.', N'11:00', N'16:00', N'https://images.unsplash.com/photo-1517248135467-4c7edcad34c4?auto=format&fit=crop&w=800&q=80', 41.0435, 29.0020, 1, 1);
END

-- Eczane (Category 8)
IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Merkez Eczanesi Beşiktaş')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Eczane')), N'Merkez Eczanesi Beşiktaş', N'Güvenilir sağlık hizmeti.', N'Barbaros Bulvarı No: 5', N'08:30', N'19:00', N'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=800&q=80', 41.0440, 29.0050, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Şifa Eczanesi Nişantaşı')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Eczane')), N'Şifa Eczanesi Nişantaşı', N'Nöbetçi olduğu günler için arayınız.', N'Rumeli Cad.', N'08:30', N'19:00', N'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=800&q=80', 41.0495, 28.9960, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Sağlık Eczanesi Abbasağa')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Eczane')), N'Sağlık Eczanesi Abbasağa', N'Güler yüzlü hizmet.', N'Abbasağa Mah.', N'08:30', N'19:00', N'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=800&q=80', 41.0470, 29.0040, 1, 1);
END

-- Hastane (Category 10)
IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Acıbadem Fulya Hastanesi')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Hastane', 'Sağlık & Güzellik')), N'Acıbadem Fulya Hastanesi', N'Tam donanımlı özel hastane.', N'Dikilitaş Mah.', N'00:00', N'23:59', N'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=800&q=80', 41.0550, 29.0000, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Amerikan Hastanesi')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Hastane', 'Sağlık & Güzellik')), N'Amerikan Hastanesi', N'Uluslararası standartlarda sağlık hizmeti.', N'Nişantaşı', N'00:00', N'23:59', N'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=800&q=80', 41.0515, 28.9910, 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE Name = N'Beşiktaş Sait Çiftçi Devlet Hastanesi')
BEGIN
    INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, Address, OpenTime, CloseTime, CoverImagePath, Latitude, Longitude, IsActive, IsApproved)
    VALUES 
    ((SELECT TOP 1 Id FROM Users WHERE Role IN ('business_owner', 'admin') OR Email LIKE '%admin%'), (SELECT TOP 1 Id FROM Categories WHERE Name IN ('Hastane', 'Sağlık & Güzellik')), N'Beşiktaş Sait Çiftçi Devlet Hastanesi', N'Devlet güvencesiyle sağlık.', N'Yıldız Mah.', N'00:00', N'23:59', N'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=800&q=80', 41.0480, 29.0080, 1, 1);
END

-- 2. Insert AI Scores and Campaigns
DECLARE @Id INT;

-- A101 Plus (Market)
SELECT @Id = Id FROM Businesses WHERE Name = N'A101 Plus Beşiktaş';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 8.2, 8, 8, 9, 7, 9);

-- Şok Market (Market)
SELECT @Id = Id FROM Businesses WHERE Name = N'Şok Market Dikilitaş';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 8.5, 8, 8, 9, 8, 8);

-- Macrocenter (Market) - Has Campaign
SELECT @Id = Id FROM Businesses WHERE Name = N'Macrocenter Nişantaşı';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 9.2, 10, 9, 6, 9, 9);
IF NOT EXISTS (SELECT 1 FROM Campaigns WHERE BusinessId = @Id) INSERT INTO Campaigns (BusinessId, Title, Description, FixedPrice, StartDate, EndDate, Status) VALUES (@Id, N'İthal Peynirlerde %20 İndirim', N'Tüm ithal peynir çeşitlerinde geçerli', 20, DATEADD(day, -1, GETDATE()), DATEADD(day, 30, GETDATE()), N'published');

-- CarrefourSA Mini (Market) - Has Campaign
SELECT @Id = Id FROM Businesses WHERE Name = N'CarrefourSA Mini Abbasağa';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 8.7, 9, 8, 8, 8, 9);
IF NOT EXISTS (SELECT 1 FROM Campaigns WHERE BusinessId = @Id) INSERT INTO Campaigns (BusinessId, Title, Description, FixedPrice, StartDate, EndDate, Status) VALUES (@Id, N'Meyve ve Sebzede Fırsat', N'Seçili ürünlerde indirim', 15, DATEADD(day, -1, GETDATE()), DATEADD(day, 30, GETDATE()), N'published');

-- EspressoLab (Kafe) - Has Campaign
SELECT @Id = Id FROM Businesses WHERE Name = N'EspressoLab Beşiktaş';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 8.8, 9, 9, 8, 9, 9);
IF NOT EXISTS (SELECT 1 FROM Campaigns WHERE BusinessId = @Id) INSERT INTO Campaigns (BusinessId, Title, Description, FixedPrice, StartDate, EndDate, Status) VALUES (@Id, N'Kahve Yanı Tatlı Hediye', N'Büyük boy kahve alana kurabiye bedava', 100, DATEADD(day, -1, GETDATE()), DATEADD(day, 30, GETDATE()), N'published');

-- Starbucks (Kafe)
SELECT @Id = Id FROM Businesses WHERE Name = N'Starbucks Çarşı';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 8.5, 9, 8, 7, 8, 10);

-- Kronotrop (Kafe) - Has Campaign
SELECT @Id = Id FROM Businesses WHERE Name = N'Kronotrop Nişantaşı';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 9.4, 9, 9, 7, 10, 9);
IF NOT EXISTS (SELECT 1 FROM Campaigns WHERE BusinessId = @Id) INSERT INTO Campaigns (BusinessId, Title, Description, FixedPrice, StartDate, EndDate, Status) VALUES (@Id, N'Çekirdek Kahve %15 İndirimli', N'Eve alacağınız çekirdeklerde', 15, DATEADD(day, -1, GETDATE()), DATEADD(day, 30, GETDATE()), N'published');

-- Moc Coffee (Kafe)
SELECT @Id = Id FROM Businesses WHERE Name = N'Moc Coffee Teşvikiye';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 9.0, 9, 9, 8, 9, 9);

-- Nusr-Et Burger (Restoran) - Has Campaign
SELECT @Id = Id FROM Businesses WHERE Name = N'Nusr-Et Burger Nişantaşı';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 9.5, 10, 9, 6, 9, 10);
IF NOT EXISTS (SELECT 1 FROM Campaigns WHERE BusinessId = @Id) INSERT INTO Campaigns (BusinessId, Title, Description, FixedPrice, StartDate, EndDate, Status) VALUES (@Id, N'Öğle Menüsü Kampanyası', N'Öğle saatlerinde seçili burgerlerde', 20, DATEADD(day, -1, GETDATE()), DATEADD(day, 30, GETDATE()), N'published');

-- Balkan Lokantası (Restoran)
SELECT @Id = Id FROM Businesses WHERE Name = N'Balkan Lokantası Beşiktaş';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 8.4, 8, 7, 10, 7, 9);

-- Midye Ahmet (Restoran) - Has Campaign
SELECT @Id = Id FROM Businesses WHERE Name = N'Midye Ahmet Çarşı';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 8.6, 7, 8, 8, 8, 10);
IF NOT EXISTS (SELECT 1 FROM Campaigns WHERE BusinessId = @Id) INSERT INTO Campaigns (BusinessId, Title, Description, FixedPrice, StartDate, EndDate, Status) VALUES (@Id, N'30 Midye Alana 10 Bedava', N'Gecelere özel', 25, DATEADD(day, -1, GETDATE()), DATEADD(day, 30, GETDATE()), N'published');

-- Karadeniz Döner (Restoran)
SELECT @Id = Id FROM Businesses WHERE Name = N'Karadeniz Döner Asım Usta';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 9.3, 8, 8, 8, 7, 9);

-- Merkez Eczanesi Beşiktaş
SELECT @Id = Id FROM Businesses WHERE Name = N'Merkez Eczanesi Beşiktaş';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 9.0, 10, 9, 8, 8, 9);

-- Şifa Eczanesi Nişantaşı
SELECT @Id = Id FROM Businesses WHERE Name = N'Şifa Eczanesi Nişantaşı';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 8.9, 10, 9, 7, 9, 9);

-- Sağlık Eczanesi Abbasağa
SELECT @Id = Id FROM Businesses WHERE Name = N'Sağlık Eczanesi Abbasağa';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 8.7, 9, 9, 8, 8, 9);

-- Acıbadem Fulya Hastanesi
SELECT @Id = Id FROM Businesses WHERE Name = N'Acıbadem Fulya Hastanesi';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 9.2, 10, 9, 6, 9, 8);

-- Amerikan Hastanesi
SELECT @Id = Id FROM Businesses WHERE Name = N'Amerikan Hastanesi';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 9.6, 10, 10, 5, 10, 9);

-- Beşiktaş Sait Çiftçi Devlet Hastanesi
SELECT @Id = Id FROM Businesses WHERE Name = N'Beşiktaş Sait Çiftçi Devlet Hastanesi';
IF NOT EXISTS (SELECT 1 FROM BusinessAIScores WHERE BusinessId = @Id) INSERT INTO BusinessAIScores (BusinessId, OverallAIScore, AvgCleanlinessScore, AvgServiceScore, AvgPriceScore, AvgAmbianceScore, AvgFoodScore) VALUES (@Id, 7.8, 8, 7, 10, 7, 9);

GO
