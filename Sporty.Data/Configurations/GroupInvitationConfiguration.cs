using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporty.Data.Entities;

namespace Sporty.Data.Configurations;

public class GroupInvitationConfiguration : IEntityTypeConfiguration<GroupInvitation>
{
    public void Configure(EntityTypeBuilder<GroupInvitation> builder)
    {
        builder.HasKey(gi => gi.GroupInvitationId);

        builder.Property(gi => gi.InvitedByUserId)
            .IsRequired();

        builder.Property(gi => gi.InvitedUserId)
            .IsRequired();

        builder.Property(gi => gi.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasDefaultValue(InvitationStatus.Pending);

        builder.Property(gi => gi.CreatedAtUtc)
            .IsRequired();

        builder.HasOne(gi => gi.Group)
            .WithMany()
            .HasForeignKey(gi => gi.GroupId)
            .IsRequired();

        builder.HasOne(gi => gi.InvitedByUser)
            .WithMany()
            .HasForeignKey(gi => gi.InvitedByUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        builder.HasOne(gi => gi.InvitedUser)
            .WithMany()
            .HasForeignKey(gi => gi.InvitedUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}