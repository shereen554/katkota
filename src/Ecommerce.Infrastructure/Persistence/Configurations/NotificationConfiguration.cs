using Ecommerce.Domain.Common;
using Ecommerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.Property(x => x.Reference).HasMaxLength(60);
        builder.Property(x => x.ProductName).HasMaxLength(250);
        UtcDates.MarkUtc(builder);
        builder.HasIndex(x => new { x.UserId, x.ReadAt, x.CreatedAt });
        // The full list (read and unread) is newest first.
        builder.HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
