using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.Infra.Tags.Mappers;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("tags", t =>
            t.HasCheckConstraint("CK_tags_slug", $"slug ~ '{CatalogText.SlugPattern}'"));

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(t => t.Name)
            .HasColumnName("name")
            .HasMaxLength(Tag.NameMaxLength)
            .IsRequired();

        builder.Property(t => t.Slug)
            .HasColumnName("slug")
            .HasMaxLength(Tag.SlugMaxLength)
            .IsRequired();

        builder.Property(t => t.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(t => t.Slug).IsUnique();
        // Names are also unique ignoring case ("Button" and "button"): a unique index on lower(name),
        // which EF Core cannot express, created by hand in the AddComponentCatalog migration.
    }
}
