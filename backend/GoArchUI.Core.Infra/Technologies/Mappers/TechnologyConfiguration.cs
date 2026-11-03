using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Enums;
using GoArchUI.Core.Infra.Common.Converters;

namespace GoArchUI.Core.Infra.Technologies.Mappers;

public class TechnologyConfiguration : IEntityTypeConfiguration<Technology>
{
    public void Configure(EntityTypeBuilder<Technology> builder)
    {
        builder.ToTable("technologies", t =>
        {
            t.HasCheckConstraint("CK_technologies_slug", $"slug ~ '{CatalogText.SlugPattern}'");
            t.HasCheckConstraint("CK_technologies_preview_type",
                $"preview_type IN ({SnakeUpperCaseEnumConverter<PreviewTypeEnum>.SqlValues()})");
        });

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(t => t.Slug)
            .HasColumnName("slug")
            .HasMaxLength(Technology.SlugMaxLength)
            .IsRequired();

        builder.Property(t => t.Name)
            .HasColumnName("name")
            .HasMaxLength(Technology.NameMaxLength)
            .IsRequired();

        builder.Property(t => t.PreviewType)
            .HasColumnName("preview_type")
            .HasConversion<SnakeUpperCaseEnumConverter<PreviewTypeEnum>>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(t => t.PreviewConfig)
            .HasColumnName("preview_config")
            .HasColumnType("jsonb");

        builder.Property(t => t.AllowedExtensions)
            .HasColumnName("allowed_extensions")
            .HasColumnType("text[]")
            .IsRequired();

        builder.Property(t => t.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(false)
            .ValueGeneratedNever();

        builder.Property(t => t.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(t => t.Slug).IsUnique();
    }
}
