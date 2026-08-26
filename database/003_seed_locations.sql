-- Idempotent sample city/district data for development.
-- Run this after 001_create_tables.sql if the location dropdowns are empty.

MERGE Cities AS target
USING (VALUES
    (N'İstanbul', 1),
    (N'Ankara', 2),
    (N'İzmir', 3),
    (N'Trabzon', 4),
    (N'Bursa', 5),
    (N'Antalya', 6),
    (N'Konya', 7),
    (N'Adana', 8)
) AS source (Name, SortOrder)
ON target.Name = source.Name
WHEN MATCHED THEN
    UPDATE SET SortOrder = source.SortOrder
WHEN NOT MATCHED THEN
    INSERT (Name, SortOrder) VALUES (source.Name, source.SortOrder);

DECLARE @Istanbul INT = (SELECT Id FROM Cities WHERE Name = N'İstanbul');
DECLARE @Ankara INT = (SELECT Id FROM Cities WHERE Name = N'Ankara');
DECLARE @Izmir INT = (SELECT Id FROM Cities WHERE Name = N'İzmir');
DECLARE @Trabzon INT = (SELECT Id FROM Cities WHERE Name = N'Trabzon');
DECLARE @Bursa INT = (SELECT Id FROM Cities WHERE Name = N'Bursa');
DECLARE @Antalya INT = (SELECT Id FROM Cities WHERE Name = N'Antalya');
DECLARE @Konya INT = (SELECT Id FROM Cities WHERE Name = N'Konya');
DECLARE @Adana INT = (SELECT Id FROM Cities WHERE Name = N'Adana');

MERGE Districts AS target
USING (VALUES
    (@Istanbul, N'Kadıköy'), (@Istanbul, N'Beşiktaş'), (@Istanbul, N'Şişli'), (@Istanbul, N'Üsküdar'), (@Istanbul, N'Bakırköy'),
    (@Ankara, N'Çankaya'), (@Ankara, N'Yenimahalle'), (@Ankara, N'Keçiören'), (@Ankara, N'Mamak'), (@Ankara, N'Etimesgut'),
    (@Izmir, N'Konak'), (@Izmir, N'Bornova'), (@Izmir, N'Karşıyaka'), (@Izmir, N'Buca'), (@Izmir, N'Çeşme'),
    (@Trabzon, N'Ortahisar'), (@Trabzon, N'Akçaabat'), (@Trabzon, N'Yomra'), (@Trabzon, N'Arsin'), (@Trabzon, N'Sürmene'),
    (@Bursa, N'Osmangazi'), (@Bursa, N'Nilüfer'), (@Bursa, N'Yıldırım'), (@Bursa, N'Mudanya'),
    (@Antalya, N'Muratpaşa'), (@Antalya, N'Konyaaltı'), (@Antalya, N'Kepez'), (@Antalya, N'Alanya'),
    (@Konya, N'Selçuklu'), (@Konya, N'Meram'), (@Konya, N'Karatay'),
    (@Adana, N'Seyhan'), (@Adana, N'Çukurova'), (@Adana, N'Yüreğir')
) AS source (CityId, Name)
ON target.CityId = source.CityId AND target.Name = source.Name
WHEN NOT MATCHED THEN
    INSERT (CityId, Name) VALUES (source.CityId, source.Name);
