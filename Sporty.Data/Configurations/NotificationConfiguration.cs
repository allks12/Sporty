using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporty.Data.Entities;

namespace Sporty.Data.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification> {
    public const int TitleMaxLength = 100;
    public const int MessageMaxLength = 500;

    public void Configure(EntityTypeBuilder<Notification> builder) {
        builder.HasKey(n => n.NotificationId);
        builder.Property(n => n.UserId)
            .IsRequired();
        builder.Property(n => n.Title)
            .IsRequired()
            .HasMaxLength(TitleMaxLength);
        builder.Property(n => n.Message)
            .IsRequired()
            .HasMaxLength(MessageMaxLength);
        builder.Property(n => n.IsRead)
            .IsRequired()
            .HasDefaultValue(false);
        builder.HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(n => new {n.UserId, n.CreatedAtUtc});
    }
}