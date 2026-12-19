-- Runs against the database you connect to (sqlcmd -d / SSMS); no USE on purpose.
SET QUOTED_IDENTIFIER ON;

-- Deactivate categories instead of deleting them
UPDATE Categories 
SET IsActive = 0 
WHERE Name IN (N'Akaryakıt', N'ATM', N'Hastane', N'Eczane', N'Eğlence');
GO
