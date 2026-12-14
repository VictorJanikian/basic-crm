using System.Text.Json;
using BasicCrm.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BasicCrm.Infrastructure.Persistence.Configurations;

public class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.Property(contact => contact.Name).HasMaxLength(160);
        builder.Property(contact => contact.Company).HasMaxLength(160);
        builder.Property(contact => contact.Phone).HasMaxLength(40);
        builder.Property(contact => contact.Email).HasMaxLength(200);
        builder.Property(contact => contact.Instagram).HasMaxLength(100);
        builder.Property(contact => contact.Source).HasMaxLength(120);

        builder.Property(contact => contact.CustomFields)
            .HasConversion(
                fields => JsonSerializer.Serialize(fields, JsonSerializerOptions.Default),
                json => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json, JsonSerializerOptions.Default) ?? new(),
                new ValueComparer<Dictionary<string, JsonElement>>(
                    (left, right) => JsonSerializer.Serialize(left, JsonSerializerOptions.Default) == JsonSerializer.Serialize(right, JsonSerializerOptions.Default),
                    fields => JsonSerializer.Serialize(fields, JsonSerializerOptions.Default).GetHashCode(),
                    fields => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(fields, JsonSerializerOptions.Default), JsonSerializerOptions.Default)!))
            .HasColumnType("TEXT")
            .HasDefaultValue(new Dictionary<string, JsonElement>());

        builder.HasOne(contact => contact.Stage)
            .WithMany()
            .HasForeignKey(contact => contact.StageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(contact => contact.Interactions)
            .WithOne(interaction => interaction.Contact)
            .HasForeignKey(interaction => interaction.ContactId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(contact => contact.StageTransitions)
            .WithOne(transition => transition.Contact)
            .HasForeignKey(transition => transition.ContactId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(contact => new { contact.ProjectId, contact.StageId });
        builder.HasIndex(contact => contact.Name);
    }
}
