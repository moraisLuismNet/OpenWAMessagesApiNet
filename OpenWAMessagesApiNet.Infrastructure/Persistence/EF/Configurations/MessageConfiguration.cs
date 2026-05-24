using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Enums;

namespace OpenWAMessagesApiNet.Infrastructure.Persistence.EF.Configurations;

public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("Messages");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .ValueGeneratedOnAdd();

        builder.Property(m => m.UserId)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(m => m.To)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(m => m.Body)
            .IsRequired();

        builder.Property(m => m.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(m => m.ErrorMessage)
            .HasMaxLength(1000);

        builder.HasIndex(m => m.UserId);
        builder.HasIndex(m => m.Status);
    }
}
