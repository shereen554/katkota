using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

internal static class UtcDates
{
    private static readonly ValueConverter<DateTime, DateTime> Utc = new(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
    private static readonly ValueConverter<DateTime?, DateTime?> NullableUtc = new(
        v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    /// <summary>Dates are stored in UTC; mark them as UTC when read so the API sends them with "Z".</summary>
    public static void MarkUtc<T>(EntityTypeBuilder<T> builder) where T : class
    {
        foreach (var p in typeof(T).GetProperties())
        {
            if (p.PropertyType == typeof(DateTime)) builder.Property(p.Name).HasConversion(Utc);
            else if (p.PropertyType == typeof(DateTime?)) builder.Property(p.Name).HasConversion(NullableUtc);
        }
    }
}
