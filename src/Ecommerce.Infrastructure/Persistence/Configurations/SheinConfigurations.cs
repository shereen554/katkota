using Ecommerce.Domain.SheinRequests;
using Ecommerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class SheinCountryConfiguration : IEntityTypeConfiguration<SheinCountry>
{
    public void Configure(EntityTypeBuilder<SheinCountry> builder)
    {
        builder.ToTable("SheinCountries", t =>
            t.HasCheckConstraint("CK_SheinCountries_ExchangeRate", "[ExchangeRate] > 0"));
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(x => x.ExchangeRate).HasPrecision(18, 6);
        builder.HasIndex(x => x.Name).HasFilter("[IsDeleted] = 0").IsUnique();
        UtcDates.MarkUtc(builder);
    }
}

public sealed class SheinRequestConfiguration : IEntityTypeConfiguration<SheinRequest>
{
    public void Configure(EntityTypeBuilder<SheinRequest> builder)
    {
        builder.ToTable("SheinRequests", t =>
        {
            t.HasCheckConstraint("CK_SheinRequests_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_SheinRequests_Prices",
                "([SheinUnitPrice] IS NULL OR [SheinUnitPrice] > 0) AND ([UnitPrice] IS NULL OR [UnitPrice] > 0) " +
                "AND ([LocalShippingFee] IS NULL OR [LocalShippingFee] >= 0) AND ([DepositRequired] IS NULL OR [DepositRequired] > 0) " +
                "AND ([DepositPaid] IS NULL OR [DepositPaid] > 0)");
        });
        builder.Ignore(x => x.Total);
        UtcDates.MarkUtc(builder);

        builder.Property(x => x.ProductUrl).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Size).HasMaxLength(50);
        builder.Property(x => x.Color).HasMaxLength(50);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.ContactName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ContactPhone).HasMaxLength(30).IsRequired();
        builder.Property(x => x.DepositPaymentMethod).HasMaxLength(100);
        builder.Property(x => x.DepositNote).HasMaxLength(500);
        builder.Property(x => x.FailureNote).HasMaxLength(1000);
        builder.Property(x => x.RefundNote).HasMaxLength(500);

        foreach (var p in new[] { nameof(SheinRequest.SheinUnitPrice), nameof(SheinRequest.UnitPrice),
                     nameof(SheinRequest.LocalShippingFee), nameof(SheinRequest.DepositRequired), nameof(SheinRequest.DepositPaid) })
            builder.Property(p).HasPrecision(18, 2);
        builder.Property(x => x.QuoteExchangeRate).HasPrecision(18, 6);

        builder.OwnsOne(x => x.DeliveryAddress, a =>
        {
            a.Property(x => x.FullName).HasColumnName("DeliveryFullName").HasMaxLength(200);
            a.Property(x => x.Phone).HasColumnName("DeliveryPhone").HasMaxLength(30);
            a.Property(x => x.Country).HasColumnName("DeliveryCountry").HasMaxLength(100);
            a.Property(x => x.City).HasColumnName("DeliveryCity").HasMaxLength(100);
            a.Property(x => x.Area).HasColumnName("DeliveryArea").HasMaxLength(100);
            a.Property(x => x.Street).HasColumnName("DeliveryStreet").HasMaxLength(250);
            a.Property(x => x.Building).HasColumnName("DeliveryBuilding").HasMaxLength(100);
            a.Property(x => x.Floor).HasColumnName("DeliveryFloor").HasMaxLength(50);
            a.Property(x => x.Apartment).HasColumnName("DeliveryApartment").HasMaxLength(50);
        });

        builder.HasIndex(x => new { x.CustomerId, x.CreatedAt });
        builder.HasIndex(x => new { x.Status, x.CreatedAt });

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Batch).WithMany(x => x.Requests).HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Images).WithOne().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class SheinRequestImageConfiguration : IEntityTypeConfiguration<SheinRequestImage>
{
    public void Configure(EntityTypeBuilder<SheinRequestImage> builder)
    {
        builder.ToTable("SheinRequestImages");
        builder.Property(x => x.Url).HasMaxLength(2000).IsRequired();
        builder.HasIndex(x => new { x.RequestId, x.SortOrder });
    }
}

public sealed class SheinBatchConfiguration : IEntityTypeConfiguration<SheinBatch>
{
    public void Configure(EntityTypeBuilder<SheinBatch> builder)
    {
        builder.ToTable("SheinBatches", t =>
        {
            t.HasCheckConstraint("CK_SheinBatches_ExchangeRate", "[ExchangeRate] > 0");
            t.HasCheckConstraint("CK_SheinBatches_Costs",
                "([TotalPaidToShein] IS NULL OR [TotalPaidToShein] >= 0) AND ([TotalShipping] IS NULL OR [TotalShipping] >= 0)");
        });
        UtcDates.MarkUtc(builder);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
        builder.Property(x => x.ExchangeRate).HasPrecision(18, 6);
        builder.Property(x => x.TotalPaidToShein).HasPrecision(18, 2);
        builder.Property(x => x.TotalShipping).HasPrecision(18, 2);
        builder.Property(x => x.SheinOrderNumber).HasMaxLength(100);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => x.OrderedAt);
        builder.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);
    }
}
