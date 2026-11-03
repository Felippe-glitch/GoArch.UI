using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.ComponentPreviews.Entity;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Infra.Common.Converters;

namespace GoArchUI.Core.Infra.ComponentPreviews.Mappers;

public class ComponentPreviewConfiguration : IEntityTypeConfiguration<ComponentPreview>
{
    public void Configure(EntityTypeBuilder<ComponentPreview> builder)
    {
        string media = $"{SnakeUpperCaseEnumConverter<PreviewKindEnum>.SqlValue(PreviewKindEnum.Image)}, " +
                       SnakeUpperCaseEnumConverter<PreviewKindEnum>.SqlValue(PreviewKindEnum.Video);
        string embed = SnakeUpperCaseEnumConverter<PreviewKindEnum>.SqlValue(PreviewKindEnum.Embed);

        builder.ToTable("component_previews", t =>
        {
            t.HasCheckConstraint("CK_component_previews_kind",
                $"kind IN ({SnakeUpperCaseEnumConverter<PreviewKindEnum>.SqlValues()})");
            t.HasCheckConstraint("CK_component_previews_source",
                $"(kind IN ({media}) AND storage_object_id IS NOT NULL AND url IS NULL) " +
                $"OR (kind = {embed} AND url IS NOT NULL AND storage_object_id IS NULL)");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(p => p.VariantId)
            .HasColumnName("variant_id")
            .IsRequired();

        builder.Property(p => p.Kind)
            .HasColumnName("kind")
            .HasConversion<SnakeUpperCaseEnumConverter<PreviewKindEnum>>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.StorageObjectId)
            .HasColumnName("storage_object_id");

        builder.Property(p => p.Url)
            .HasColumnName("url")
            .HasColumnType("text");

        builder.Property(p => p.AltText)
            .HasColumnName("alt_text")
            .HasMaxLength(ComponentPreview.AltTextMaxLength);

        builder.Property(p => p.SortOrder)
            .HasColumnName("sort_order")
            .HasDefaultValue(0)
            .ValueGeneratedNever();

        builder.Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Ignore(p => p.IsMedia);

        // Removing a preview leaves the stored file for the cleanup job; a file still shown somewhere
        // cannot be deleted.
        builder.HasOne<StorageObject>()
            .WithMany()
            .HasForeignKey(p => p.StorageObjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.VariantId, p.SortOrder });
        builder.HasIndex(p => p.StorageObjectId);
    }
}
