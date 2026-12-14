using Ecommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(EcommerceDbContext))]
[Migration("20260918203000_CatalogIntegerIds")]
public partial class CatalogIntegerIds : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            -- Keep the old GUID columns until every relationship has been mapped to the new IDs.
            ALTER TABLE dbo.Companies ADD NewId int IDENTITY(1,1) NOT NULL;
            ALTER TABLE dbo.Brands ADD NewId int IDENTITY(1,1) NOT NULL, NewCompanyId int NULL;
            ALTER TABLE dbo.Categories ADD NewId int IDENTITY(1,1) NOT NULL, NewParentCategoryId int NULL;
            ALTER TABLE dbo.Products ADD NewId int IDENTITY(1,1) NOT NULL, NewBrandId int NULL, NewCategoryId int NULL;
            ALTER TABLE dbo.ProductVariants ADD NewProductId int NULL;
            ALTER TABLE dbo.ProductImages ADD NewProductId int NULL;
            """);
        migrationBuilder.Sql("""

            UPDATE b SET NewCompanyId = c.NewId FROM dbo.Brands b JOIN dbo.Companies c ON c.Id = b.CompanyId;
            UPDATE c SET NewParentCategoryId = p.NewId FROM dbo.Categories c JOIN dbo.Categories p ON p.Id = c.ParentCategoryId;
            UPDATE p SET NewBrandId = b.NewId, NewCategoryId = c.NewId
                FROM dbo.Products p JOIN dbo.Brands b ON b.Id = p.BrandId JOIN dbo.Categories c ON c.Id = p.CategoryId;
            UPDATE v SET NewProductId = p.NewId FROM dbo.ProductVariants v JOIN dbo.Products p ON p.Id = v.ProductId;
            UPDATE i SET NewProductId = p.NewId FROM dbo.ProductImages i JOIN dbo.Products p ON p.Id = i.ProductId;

            IF EXISTS (SELECT 1 FROM dbo.Brands WHERE NewCompanyId IS NULL)
                OR EXISTS (SELECT 1 FROM dbo.Products WHERE NewBrandId IS NULL OR NewCategoryId IS NULL)
                OR EXISTS (SELECT 1 FROM dbo.ProductVariants WHERE NewProductId IS NULL)
                OR EXISTS (SELECT 1 FROM dbo.ProductImages WHERE NewProductId IS NULL)
                THROW 51000, 'Catalog ID migration found an unmapped relationship.', 1;

            ALTER TABLE dbo.ProductImages DROP CONSTRAINT FK_ProductImages_Products_ProductId;
            ALTER TABLE dbo.ProductVariants DROP CONSTRAINT FK_ProductVariants_Products_ProductId;
            ALTER TABLE dbo.Products DROP CONSTRAINT FK_Products_Brands_BrandId;
            ALTER TABLE dbo.Products DROP CONSTRAINT FK_Products_Categories_CategoryId;
            ALTER TABLE dbo.Brands DROP CONSTRAINT FK_Brands_Companies_CompanyId;
            ALTER TABLE dbo.Categories DROP CONSTRAINT FK_Categories_Categories_ParentCategoryId;

            DROP INDEX IX_ProductImages_ProductId ON dbo.ProductImages;
            DROP INDEX IX_ProductVariants_ProductId ON dbo.ProductVariants;
            DROP INDEX IX_Products_BrandId ON dbo.Products;
            DROP INDEX IX_Products_CategoryId ON dbo.Products;
            DROP INDEX IX_Brands_CompanyId_Name ON dbo.Brands;
            DROP INDEX IX_Categories_ParentCategoryId ON dbo.Categories;

            ALTER TABLE dbo.ProductImages DROP COLUMN ProductId;
            ALTER TABLE dbo.ProductVariants DROP COLUMN ProductId;
            ALTER TABLE dbo.Products DROP COLUMN BrandId, CategoryId;
            ALTER TABLE dbo.Brands DROP COLUMN CompanyId;
            ALTER TABLE dbo.Categories DROP COLUMN ParentCategoryId;

            EXEC sp_rename 'dbo.ProductImages.NewProductId', 'ProductId', 'COLUMN';
            EXEC sp_rename 'dbo.ProductVariants.NewProductId', 'ProductId', 'COLUMN';
            EXEC sp_rename 'dbo.Products.NewBrandId', 'BrandId', 'COLUMN';
            EXEC sp_rename 'dbo.Products.NewCategoryId', 'CategoryId', 'COLUMN';
            EXEC sp_rename 'dbo.Brands.NewCompanyId', 'CompanyId', 'COLUMN';
            EXEC sp_rename 'dbo.Categories.NewParentCategoryId', 'ParentCategoryId', 'COLUMN';
            """);
        migrationBuilder.Sql("""

            ALTER TABLE dbo.ProductImages ALTER COLUMN ProductId int NOT NULL;
            ALTER TABLE dbo.ProductVariants ALTER COLUMN ProductId int NOT NULL;
            ALTER TABLE dbo.Products ALTER COLUMN BrandId int NOT NULL;
            ALTER TABLE dbo.Products ALTER COLUMN CategoryId int NOT NULL;
            ALTER TABLE dbo.Brands ALTER COLUMN CompanyId int NOT NULL;

            ALTER TABLE dbo.Products DROP CONSTRAINT PK_Products;
            ALTER TABLE dbo.Brands DROP CONSTRAINT PK_Brands;
            ALTER TABLE dbo.Categories DROP CONSTRAINT PK_Categories;
            ALTER TABLE dbo.Companies DROP CONSTRAINT PK_Companies;
            ALTER TABLE dbo.Products DROP COLUMN Id;
            ALTER TABLE dbo.Brands DROP COLUMN Id;
            ALTER TABLE dbo.Categories DROP COLUMN Id;
            ALTER TABLE dbo.Companies DROP COLUMN Id;
            EXEC sp_rename 'dbo.Products.NewId', 'Id', 'COLUMN';
            EXEC sp_rename 'dbo.Brands.NewId', 'Id', 'COLUMN';
            EXEC sp_rename 'dbo.Categories.NewId', 'Id', 'COLUMN';
            EXEC sp_rename 'dbo.Companies.NewId', 'Id', 'COLUMN';
            ALTER TABLE dbo.Companies ADD CONSTRAINT PK_Companies PRIMARY KEY (Id);
            ALTER TABLE dbo.Brands ADD CONSTRAINT PK_Brands PRIMARY KEY (Id);
            ALTER TABLE dbo.Categories ADD CONSTRAINT PK_Categories PRIMARY KEY (Id);
            ALTER TABLE dbo.Products ADD CONSTRAINT PK_Products PRIMARY KEY (Id);

            CREATE UNIQUE INDEX IX_Brands_CompanyId_Name ON dbo.Brands (CompanyId, Name) WHERE IsDeleted = 0;
            CREATE INDEX IX_Categories_ParentCategoryId ON dbo.Categories (ParentCategoryId);
            CREATE INDEX IX_Products_BrandId ON dbo.Products (BrandId);
            CREATE INDEX IX_Products_CategoryId ON dbo.Products (CategoryId);
            CREATE INDEX IX_ProductVariants_ProductId ON dbo.ProductVariants (ProductId);
            CREATE INDEX IX_ProductImages_ProductId ON dbo.ProductImages (ProductId);

            ALTER TABLE dbo.Brands ADD CONSTRAINT FK_Brands_Companies_CompanyId FOREIGN KEY (CompanyId) REFERENCES dbo.Companies (Id) ON DELETE NO ACTION;
            ALTER TABLE dbo.Categories ADD CONSTRAINT FK_Categories_Categories_ParentCategoryId FOREIGN KEY (ParentCategoryId) REFERENCES dbo.Categories (Id) ON DELETE NO ACTION;
            ALTER TABLE dbo.Products ADD CONSTRAINT FK_Products_Brands_BrandId FOREIGN KEY (BrandId) REFERENCES dbo.Brands (Id) ON DELETE NO ACTION;
            ALTER TABLE dbo.Products ADD CONSTRAINT FK_Products_Categories_CategoryId FOREIGN KEY (CategoryId) REFERENCES dbo.Categories (Id) ON DELETE NO ACTION;
            ALTER TABLE dbo.ProductVariants ADD CONSTRAINT FK_ProductVariants_Products_ProductId FOREIGN KEY (ProductId) REFERENCES dbo.Products (Id) ON DELETE CASCADE;
            ALTER TABLE dbo.ProductImages ADD CONSTRAINT FK_ProductImages_Products_ProductId FOREIGN KEY (ProductId) REFERENCES dbo.Products (Id) ON DELETE CASCADE;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("Reverting catalog integer IDs would change public IDs and is intentionally unsupported.");
}
