using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.ComponentFiles.Entity;

namespace GoArchUI.Core.Infra.ComponentFiles.Mappers;

public class ComponentFileConfiguration : IEntityTypeConfiguration<ComponentFile>
{
    public void Configure(EntityTypeBuilder<ComponentFile> builder)
    {
        builder.ToTable("component_files", t => t.HasCheckConstraint("CK_component_files_path",
            @"path !~ '^/' AND path !~ '\\' AND path !~ '(^|/)\.\.(/|$)'"));

        builder.HasKey(f => f.Id);

        builder.Property(f => f.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(f => f.VariantId)
            .HasColumnName("variant_id")
            .IsRequired();

        builder.Property(f => f.Path)
            .HasColumnName("path")
            .HasMaxLength(CatalogText.FilePathMaxLength)
            .IsRequired();

        builder.Property(f => f.Content)
            .HasColumnName("content")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(f => f.SizeBytes)
            .HasColumnName("size_bytes")
            .IsRequired();

        builder.Property(f => f.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.HasIndex(f => new { f.VariantId, f.Path }).IsUnique();
    }
}
