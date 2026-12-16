using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BasicCrm.Infrastructure.Persistence.Configurations;

public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.Property(message => message.SentAt).HasConversion(LocalWallClockConverter.Instance);
        builder.Property(message => message.Sender).HasMaxLength(20);
        builder.HasIndex(message => new { message.InteractionId, message.Order });
    }
}
