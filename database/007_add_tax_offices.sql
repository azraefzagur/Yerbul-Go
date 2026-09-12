-- 006_add_tax_offices.sql
-- Create TaxOffices table if not exists

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TaxOffices]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[TaxOffices] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [CityId] INT NOT NULL,
        [Name] NVARCHAR(100) NOT NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        FOREIGN KEY ([CityId]) REFERENCES [dbo].[Cities] ([Id]) ON DELETE CASCADE
    );
END
GO

-- Demo veriler (Ankara, İstanbul, İzmir için)
-- Ankara (genelde CityId = 6)
DECLARE @AnkaraId INT = (SELECT Id FROM Cities WHERE Name = 'Ankara');
IF @AnkaraId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM TaxOffices WHERE CityId = @AnkaraId)
BEGIN
    INSERT INTO TaxOffices (CityId, Name, IsActive) VALUES 
    (@AnkaraId, 'Ulus Vergi Dairesi', 1),
    (@AnkaraId, 'Dikmen Vergi Dairesi', 1),
    (@AnkaraId, 'Çankaya Vergi Dairesi', 1);
END

-- İstanbul (genelde CityId = 34)
DECLARE @IstanbulId INT = (SELECT Id FROM Cities WHERE Name = 'İstanbul');
IF @IstanbulId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM TaxOffices WHERE CityId = @IstanbulId)
BEGIN
    INSERT INTO TaxOffices (CityId, Name, IsActive) VALUES 
    (@IstanbulId, 'Beşiktaş Vergi Dairesi', 1),
    (@IstanbulId, 'Şişli Vergi Dairesi', 1),
    (@IstanbulId, 'Kadıköy Vergi Dairesi', 1),
    (@IstanbulId, 'Beyoğlu Vergi Dairesi', 1);
END

-- İzmir (genelde CityId = 35)
DECLARE @IzmirId INT = (SELECT Id FROM Cities WHERE Name = 'İzmir');
IF @IzmirId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM TaxOffices WHERE CityId = @IzmirId)
BEGIN
    INSERT INTO TaxOffices (CityId, Name, IsActive) VALUES 
    (@IzmirId, 'Konak Vergi Dairesi', 1),
    (@IzmirId, 'Bornova Vergi Dairesi', 1),
    (@IzmirId, 'Karşıyaka Vergi Dairesi', 1);
END
GO
