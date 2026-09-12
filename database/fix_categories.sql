SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

INSERT INTO Categories (Name, Slug, MapIcon) VALUES ('Market', 'market', 'cart');
INSERT INTO Categories (Name, Slug, MapIcon) VALUES ('Eczane', 'eczane', 'health');
GO

UPDATE Businesses SET CategoryId = (SELECT Id FROM Categories WHERE Name = 'Market') WHERE Name = 'Migros Jet';
UPDATE Businesses SET CategoryId = (SELECT Id FROM Categories WHERE Name = 'Eczane') WHERE Name = 'Merkez Eczanesi';
UPDATE Categories SET Name = 'Restoran' WHERE Name = 'Restoranlar';
UPDATE Categories SET Name = 'Kafe' WHERE Name = 'Kafeler';
GO
