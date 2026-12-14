using Ecommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(EcommerceDbContext))]
[Migration("20261116090000_SharedBrands")]
public partial class SharedBrands : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE dbo.CompanyBrands (
                CompanyId int NOT NULL,
                BrandId int NOT NULL,
                CONSTRAINT PK_CompanyBrands PRIMARY KEY (CompanyId, BrandId),
                CONSTRAINT FK_CompanyBrands_Companies_CompanyId FOREIGN KEY (CompanyId) REFERENCES dbo.Companies(Id),
                CONSTRAINT FK_CompanyBrands_Brands_BrandId FOREIGN KEY (BrandId) REFERENCES dbo.Brands(Id)
            );
            CREATE INDEX IX_CompanyBrands_BrandId ON dbo.CompanyBrands(BrandId);
            INSERT dbo.CompanyBrands (CompanyId, BrandId)
                SELECT CompanyId, Id FROM dbo.Brands WHERE IsDeleted = 0;

            -- Preserve all product references and company links while choosing one canonical row per name.
            SELECT b.Id, MIN(c.Id) AS CanonicalId
            INTO #BrandMerge
            FROM dbo.Brands b
            JOIN dbo.Brands c ON c.IsDeleted = 0
                AND UPPER(LTRIM(RTRIM(c.Name))) = UPPER(LTRIM(RTRIM(b.Name)))
            WHERE b.IsDeleted = 0
            GROUP BY b.Id;

            INSERT dbo.CompanyBrands (CompanyId, BrandId)
                SELECT DISTINCT cb.CompanyId, m.CanonicalId
                FROM dbo.CompanyBrands cb JOIN #BrandMerge m ON cb.BrandId = m.Id
                WHERE m.Id <> m.CanonicalId
                  AND NOT EXISTS (SELECT 1 FROM dbo.CompanyBrands existing
                                  WHERE existing.CompanyId = cb.CompanyId AND existing.BrandId = m.CanonicalId);
            UPDATE p SET BrandId = m.CanonicalId
                FROM dbo.Products p JOIN #BrandMerge m ON p.BrandId = m.Id
                WHERE m.Id <> m.CanonicalId;
            DELETE cb FROM dbo.CompanyBrands cb JOIN #BrandMerge m ON cb.BrandId = m.Id WHERE m.Id <> m.CanonicalId;
            DELETE b FROM dbo.Brands b JOIN #BrandMerge m ON b.Id = m.Id WHERE m.Id <> m.CanonicalId;
            DROP TABLE #BrandMerge;

            ALTER TABLE dbo.Brands DROP CONSTRAINT FK_Brands_Companies_CompanyId;
            DROP INDEX IX_Brands_CompanyId_Name ON dbo.Brands;
            ALTER TABLE dbo.Brands DROP COLUMN CompanyId;
            ALTER TABLE dbo.Brands ADD NormalizedName AS UPPER(LTRIM(RTRIM([Name]))) PERSISTED;
            CREATE UNIQUE INDEX IX_Brands_NormalizedName ON dbo.Brands(NormalizedName) WHERE IsDeleted = 0;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("Shared Brand migration merges duplicate rows and cannot be reversed without losing associations.");
}
