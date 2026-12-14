/* Demo delivery zones and SHEIN countries (needed to test checkout and SHEIN requests).
   Run after demo-data.sql in MonsterASP: Databases > db85541 > Run T-SQL. Safe to run again. */
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRAN;

DECLARE @now DATETIME2 = SYSUTCDATETIME();

/* Delivery zones (fee in EGP) */
INSERT INTO DeliveryZones (Name, Fee, IsActive, IsDeleted, CreatedAt)
SELECT v.Name, v.Fee, 1, 0, @now
FROM (VALUES (N'Cairo', 50.00), (N'Giza', 50.00), (N'Alexandria', 75.00), (N'Upper Egypt', 100.00)) v(Name, Fee)
WHERE NOT EXISTS (SELECT 1 FROM DeliveryZones z WHERE z.Name = v.Name AND z.IsDeleted = 0);

/* Free delivery for orders of 5000 EGP or more (the settings table has a single row, Id = 1) */
IF NOT EXISTS (SELECT 1 FROM DeliverySettings WHERE Id = 1)
    INSERT INTO DeliverySettings (Id, FreeDeliveryThreshold, UpdatedAt) VALUES (1, 5000.00, @now);
ELSE
    UPDATE DeliverySettings SET FreeDeliveryThreshold = 5000.00, UpdatedAt = @now
    WHERE Id = 1 AND FreeDeliveryThreshold IS NULL;

/* SHEIN countries: currency and demo exchange rate to EGP */
INSERT INTO SheinCountries (Name, CurrencyCode, ExchangeRate, IsActive, IsDeleted, CreatedAt)
SELECT v.Name, v.Code, v.Rate, 1, 0, @now
FROM (VALUES (N'Saudi Arabia', N'SAR', 13.20), (N'United Arab Emirates', N'AED', 13.50), (N'Turkey', N'TRY', 1.45)) v(Name, Code, Rate)
WHERE NOT EXISTS (SELECT 1 FROM SheinCountries c WHERE c.Name = v.Name AND c.IsDeleted = 0);

COMMIT;

SELECT (SELECT COUNT(*) FROM DeliveryZones WHERE IsDeleted = 0) AS DeliveryZones,
       (SELECT FreeDeliveryThreshold FROM DeliverySettings WHERE Id = 1) AS FreeDeliveryFrom,
       (SELECT COUNT(*) FROM SheinCountries WHERE IsDeleted = 0) AS SheinCountries;
