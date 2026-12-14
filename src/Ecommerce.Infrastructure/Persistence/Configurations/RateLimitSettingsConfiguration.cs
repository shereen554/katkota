using Ecommerce.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class RateLimitSettingsConfiguration : IEntityTypeConfiguration<RateLimitSettings>
{
    public void Configure(EntityTypeBuilder<RateLimitSettings> builder)
    {
        builder.ToTable("RateLimitSettings", t =>
        {
            t.HasCheckConstraint("CK_RateLimitSettings_Singleton", "[Id] = 1");
            t.HasCheckConstraint("CK_RateLimitSettings_Positive",
                "[LoginMaxFailures] > 0 AND [LoginWindowMinutes] > 0 AND [LoginBlockMinutes] > 0 AND " +
                "[RegisterPerHour] > 0 AND [ChatMessagesPerMinute] > 0 AND [RefreshPerMinute] > 0");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        UtcDates.MarkUtc(builder);
        builder.HasData(new RateLimitSettings { Id = RateLimitSettings.SingletonId });
    }
}
