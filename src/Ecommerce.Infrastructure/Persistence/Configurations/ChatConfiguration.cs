using Ecommerce.Domain.Chat;
using Ecommerce.Domain.Orders;
using Ecommerce.Domain.SheinRequests;
using Ecommerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("Conversations", t => t.HasCheckConstraint("CK_Conversations_Target",
            "([OrderId] IS NOT NULL AND [SheinRequestId] IS NULL) OR ([OrderId] IS NULL AND [SheinRequestId] IS NOT NULL)"));
        builder.Property(x => x.Reference).HasMaxLength(60).IsRequired();
        UtcDates.MarkUtc(builder);
        builder.HasIndex(x => x.OrderId).IsUnique().HasFilter("[OrderId] IS NOT NULL");
        builder.HasIndex(x => x.SheinRequestId).IsUnique().HasFilter("[SheinRequestId] IS NOT NULL");
        builder.HasIndex(x => new { x.CustomerId, x.LastMessageAt });
        builder.HasIndex(x => new { x.IsClosed, x.LastSender, x.LastMessageAt });
        builder.HasIndex(x => new { x.LastMessageAt, x.Id }).IsDescending(true, false).HasFilter("[LastMessageAt] IS NOT NULL");
        // Unread badges sum only these rows.
        builder.HasIndex(x => x.AdminUnreadCount).HasFilter("[AdminUnreadCount] > 0");
        builder.HasIndex(x => new { x.CustomerId, x.CustomerUnreadCount }).HasFilter("[CustomerUnreadCount] > 0");
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SheinRequest>().WithMany().HasForeignKey(x => x.SheinRequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Messages).WithOne().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("ChatMessages", t => t.HasCheckConstraint("CK_ChatMessages_Content",
            "[Text] IS NOT NULL OR [ImageUrl] IS NOT NULL OR [Kind] = 2"));
        builder.Property(x => x.Text).HasMaxLength(2000);
        builder.Property(x => x.ImageUrl).HasMaxLength(2000);
        builder.Property(x => x.QuoteUnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.QuoteTotal).HasPrecision(18, 2);
        builder.Property(x => x.QuoteDeposit).HasPrecision(18, 2);
        UtcDates.MarkUtc(builder);
        builder.HasIndex(x => new { x.ConversationId, x.CreatedAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
