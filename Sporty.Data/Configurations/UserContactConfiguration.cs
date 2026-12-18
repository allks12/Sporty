using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporty.Data.Entities;

namespace Sporty.Data.Configurations;

public class UserContactConfiguration : IEntityTypeConfiguration<UserContact>
{
    public const int ContactTypeMaxLength = 50;
    public const int ContactValueMaxLength = 200;
    public void Configure(EntityTypeBuilder<UserContact> builder)
    {
        builder.HasKey(uc => uc.UserContactId);

        builder.Property(uc => uc.UserId)
            .IsRequired();

        builder.Property(uc => uc.ContactType)
            .IsRequired()
            .HasMaxLength(ContactTypeMaxLength);

        builder.Property(uc => uc.ContactValue)
            .IsRequired()
            .HasMaxLength(ContactValueMaxLength);

        builder.HasOne(uc => uc.User)
            .WithMany(u => u.Contacts)
            .HasForeignKey(uc => uc.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        
        builder.HasIndex(uc => uc.UserId);
    }
}