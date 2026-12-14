/* Demo catalog data for the frontend (companies, brands, categories, products, variants, offers).
   Run in MonsterASP: Databases > db85541 > Run T-SQL. Safe to run again: it only adds what is missing.
   It does not create user accounts (passwords must be hashed by the API): register them through
   POST /api/auth/register instead. */
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRAN;

DECLARE @now DATETIME2 = SYSUTCDATETIME();

/* Companies */
INSERT INTO Companies (Name, Description, Website, PreparationDays, IsActive, IsDeleted, CreatedAt)
SELECT v.Name, v.Description, v.Website, v.Days, 1, 0, @now
FROM (VALUES
    (N'Demo North Company', N'Electronics supplier (demo).', N'https://example.com/north', 2),
    (N'Demo South Company', N'Accessories supplier (demo).', N'https://example.com/south', 3)
) v(Name, Description, Website, Days)
WHERE NOT EXISTS (SELECT 1 FROM Companies c WHERE c.Name = v.Name);

/* Brands */
INSERT INTO Brands (Name, Description, IsActive, IsDeleted, CreatedAt)
SELECT v.Name, v.Description, 1, 0, @now
FROM (VALUES
    (N'Demo Shared Brand', N'Demo brand sold by both companies.'),
    (N'Nova', N'Phones and tablets (demo).'),
    (N'Volt', N'Chargers and cables (demo).')
) v(Name, Description)
WHERE NOT EXISTS (SELECT 1 FROM Brands b WHERE b.NormalizedName = UPPER(LTRIM(RTRIM(v.Name))));

/* Categories (Phones and Tablets under Electronics) */
INSERT INTO Categories (Name, SearchName, Slug, Description, IsActive, IsDeleted, CreatedAt)
SELECT v.Name, LOWER(v.Name), v.Slug, v.Description, 1, 0, @now
FROM (VALUES
    (N'Electronics', N'electronics', N'All electronic devices.'),
    (N'Accessories', N'accessories', N'Chargers, cables and covers.')
) v(Name, Slug, Description)
WHERE NOT EXISTS (SELECT 1 FROM Categories c WHERE c.Slug = v.Slug AND c.IsDeleted = 0);

DECLARE @electronics INT = (SELECT Id FROM Categories WHERE Slug = N'electronics' AND IsDeleted = 0);
INSERT INTO Categories (Name, SearchName, Slug, Description, ParentCategoryId, IsActive, IsDeleted, CreatedAt)
SELECT v.Name, LOWER(v.Name), v.Slug, v.Description, @electronics, 1, 0, @now
FROM (VALUES
    (N'Demo Phones', N'demo-phones', N'Smartphones.'),
    (N'Tablets', N'tablets', N'Tablets.')
) v(Name, Slug, Description)
WHERE NOT EXISTS (SELECT 1 FROM Categories c WHERE c.Slug = v.Slug AND c.IsDeleted = 0);

/* Products: Name, Slug, Brand, Category slug, Featured, Short description */
DECLARE @products TABLE (Name NVARCHAR(250), Slug NVARCHAR(280), Brand NVARCHAR(200) NULL,
    CategorySlug NVARCHAR(220), Featured BIT, Short NVARCHAR(1000));
INSERT INTO @products VALUES
    (N'Demo Phone',           N'demo-phone',           N'Demo Shared Brand', N'demo-phones', 1, N'6.1" screen, 128 GB.'),
    (N'Nova X1',              N'nova-x1',              N'Nova',              N'demo-phones', 1, N'6.5" screen, dual camera.'),
    (N'Nova X1 Pro',          N'nova-x1-pro',          N'Nova',              N'demo-phones', 0, N'6.7" screen, triple camera.'),
    (N'Nova Tab 10',          N'nova-tab-10',          N'Nova',              N'tablets',     1, N'10" tablet for study and work.'),
    (N'Volt Fast Charger 30W',N'volt-fast-charger-30w',N'Volt',              N'accessories', 0, N'USB-C fast charger.'),
    (N'Volt USB-C Cable 1m',  N'volt-usb-c-cable-1m',  N'Volt',              N'accessories', 0, N'Braided cable.'),
    (N'Demo Generic Charger', N'demo-generic-charger', NULL,                 N'accessories', 0, N'Unbranded charger.'),
    (N'Clear Phone Case',     N'clear-phone-case',     NULL,                 N'accessories', 0, N'Transparent case.');

INSERT INTO Products (Name, SearchName, Slug, ShortDescription, Description, BrandId, CategoryId,
    IsFeatured, IsActive, IsPublished, PublishedAt, IsDeleted, CreatedAt)
SELECT p.Name, LOWER(p.Name), p.Slug, p.Short, p.Short + N' Demo product for frontend testing.',
    (SELECT Id FROM Brands b WHERE b.NormalizedName = UPPER(p.Brand)),
    (SELECT Id FROM Categories c WHERE c.Slug = p.CategorySlug AND c.IsDeleted = 0),
    p.Featured, 1, 1, @now, 0, @now
FROM @products p
WHERE NOT EXISTS (SELECT 1 FROM Products x WHERE x.Slug = p.Slug AND x.IsDeleted = 0);

/* Variants: Product slug, SKU */
DECLARE @variants TABLE (ProductSlug NVARCHAR(280), Sku NVARCHAR(100));
INSERT INTO @variants VALUES
    (N'demo-phone', N'DEMO-PHONE-128'),
    (N'nova-x1', N'NOVA-X1-128'), (N'nova-x1', N'NOVA-X1-256'),
    (N'nova-x1-pro', N'NOVA-X1PRO-256'),
    (N'nova-tab-10', N'NOVA-TAB10-64'),
    (N'volt-fast-charger-30w', N'VOLT-CHG-30W'),
    (N'volt-usb-c-cable-1m', N'VOLT-CBL-1M'),
    (N'demo-generic-charger', N'DEMO-CHARGER-USB-C'),
    (N'clear-phone-case', N'CASE-CLEAR-01');

INSERT INTO ProductVariants (Id, ProductId, Sku, IsActive, IsDeleted, CreatedAt)
SELECT NEWID(), (SELECT Id FROM Products x WHERE x.Slug = v.ProductSlug AND x.IsDeleted = 0), v.Sku, 1, 0, @now
FROM @variants v
WHERE NOT EXISTS (SELECT 1 FROM ProductVariants pv WHERE pv.Sku = v.Sku);

/* Company <-> brand links */
INSERT INTO CompanyBrands (CompanyId, BrandId)
SELECT c.Id, b.Id
FROM (VALUES (N'Demo North Company', N'Demo Shared Brand'), (N'Demo South Company', N'Demo Shared Brand'),
             (N'Demo North Company', N'Nova'), (N'Demo South Company', N'Volt')) v(Company, Brand)
JOIN Companies c ON c.Name = v.Company
JOIN Brands b ON b.NormalizedName = UPPER(v.Brand)
WHERE NOT EXISTS (SELECT 1 FROM CompanyBrands cb WHERE cb.CompanyId = c.Id AND cb.BrandId = b.Id);

/* Offers: Company, SKU, price, stock, discount price (optional, valid for 30 days) */
INSERT INTO CompanyVariantOffers (CompanyId, ProductVariantId, Price, StockQuantity, DiscountPrice,
    DiscountStartsAt, DiscountEndsAt, IsActive)
SELECT c.Id, pv.Id, v.Price, v.Stock, v.Discount,
    CASE WHEN v.Discount IS NULL THEN NULL ELSE @now END,
    CASE WHEN v.Discount IS NULL THEN NULL ELSE DATEADD(DAY, 30, @now) END, 1
FROM (VALUES
    (N'Demo North Company', N'DEMO-PHONE-128',     100.00, 10, NULL),
    (N'Demo South Company', N'DEMO-PHONE-128',     120.00,  6, NULL),
    (N'Demo North Company', N'NOVA-X1-128',       8500.00, 15, 7999.00),
    (N'Demo North Company', N'NOVA-X1-256',       9500.00,  8, NULL),
    (N'Demo North Company', N'NOVA-X1PRO-256',   12500.00,  5, NULL),
    (N'Demo North Company', N'NOVA-TAB10-64',     6200.00, 12, 5800.00),
    (N'Demo South Company', N'VOLT-CHG-30W',       450.00, 40, NULL),
    (N'Demo South Company', N'VOLT-CBL-1M',        150.00, 60, 120.00),
    (N'Demo North Company', N'DEMO-CHARGER-USB-C',  25.00, 15, NULL),
    (N'Demo South Company', N'DEMO-CHARGER-USB-C',  28.00,  7, NULL),
    (N'Demo South Company', N'CASE-CLEAR-01',       90.00, 100, NULL)
) v(Company, Sku, Price, Stock, Discount)
JOIN Companies c ON c.Name = v.Company
JOIN ProductVariants pv ON pv.Sku = v.Sku
WHERE NOT EXISTS (SELECT 1 FROM CompanyVariantOffers o WHERE o.CompanyId = c.Id AND o.ProductVariantId = pv.Id);

COMMIT;

SELECT (SELECT COUNT(*) FROM Companies) AS Companies, (SELECT COUNT(*) FROM Brands) AS Brands,
       (SELECT COUNT(*) FROM Categories) AS Categories, (SELECT COUNT(*) FROM Products) AS Products,
       (SELECT COUNT(*) FROM ProductVariants) AS Variants, (SELECT COUNT(*) FROM CompanyVariantOffers) AS Offers;
