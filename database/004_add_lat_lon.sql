-- Add Latitude and Longitude to Businesses table if they don't exist
IF COL_LENGTH('Businesses', 'Latitude') IS NULL
BEGIN
    ALTER TABLE Businesses ADD Latitude DECIMAL(10,6) NULL;
END

IF COL_LENGTH('Businesses', 'Longitude') IS NULL
BEGIN
    ALTER TABLE Businesses ADD Longitude DECIMAL(10,6) NULL;
END
GO
