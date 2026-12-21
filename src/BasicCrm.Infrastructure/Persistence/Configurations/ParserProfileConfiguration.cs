using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BasicCrm.Infrastructure.Persistence.Configurations;

public class ParserProfileConfiguration : IEntityTypeConfiguration<ParserProfile>
{
    public void Configure(EntityTypeBuilder<ParserProfile> builder)
    {
        builder.Property(profile => profile.Name).HasMaxLength(120);
        builder.Property(profile => profile.Format).HasMaxLength(20);
        builder.Property(profile => profile.DateFormat).HasMaxLength(60);
        builder.Property(profile => profile.DefaultKey).HasMaxLength(40);
        builder.HasIndex(profile => profile.DefaultKey).IsUnique();
    }
}
