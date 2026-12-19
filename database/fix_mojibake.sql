-- Runs against the database you connect to (sqlcmd -d / SSMS); no USE on purpose.
SET QUOTED_IDENTIFIER ON;

DECLARE @Mojibake TABLE (Bad NVARCHAR(10), Good NVARCHAR(10));
INSERT INTO @Mojibake (Bad, Good) VALUES 
(N'ÅŸ', N'ş'), (N'Åž', N'Ş'),
(N'Ä±', N'ı'), (N'Ä°', N'İ'),
(N'Ã§', N'ç'), (N'Ã‡', N'Ç'),
(N'Ã¶', N'ö'), (N'Ã–', N'Ö'),
(N'Ã¼', N'ü'), (N'Ãœ', N'Ü'),
(N'ÄŸ', N'ğ'), (N'Äž', N'Ğ');

DECLARE @Bad NVARCHAR(10), @Good NVARCHAR(10);
DECLARE cursor_moji CURSOR FOR SELECT Bad, Good FROM @Mojibake;

OPEN cursor_moji;
FETCH NEXT FROM cursor_moji INTO @Bad, @Good;

WHILE @@FETCH_STATUS = 0
BEGIN
    UPDATE Businesses 
    SET Name = REPLACE(Name, @Bad, @Good),
        Address = REPLACE(Address, @Bad, @Good),
        Description = REPLACE(Description, @Bad, @Good)
    WHERE Id > 4 AND (Name LIKE '%' + @Bad + '%' OR Address LIKE '%' + @Bad + '%' OR Description LIKE '%' + @Bad + '%');

    UPDATE Campaigns 
    SET Title = REPLACE(Title, @Bad, @Good),
        Description = REPLACE(Description, @Bad, @Good)
    WHERE BusinessId > 4 AND (Title LIKE '%' + @Bad + '%' OR Description LIKE '%' + @Bad + '%');

    FETCH NEXT FROM cursor_moji INTO @Bad, @Good;
END;
CLOSE cursor_moji;
DEALLOCATE cursor_moji;
GO
