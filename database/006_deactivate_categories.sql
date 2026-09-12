SET QUOTED_IDENTIFIER ON;
USE YerbulDB;
GO

-- Deactivate categories instead of deleting them
UPDATE Categories 
SET IsActive = 0 
WHERE Name IN (N'Akaryakıt', N'ATM', N'Hastane', N'Eczane', N'Eğlence');
GO
