using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.Technologies.Entity;

namespace GoArchUI.Core.Infra.ComponentVariants.Mappers;

public class ComponentVariantConfiguration : IEntityTypeConfiguration<ComponentVariant>
{
    public void Configure(EntityTypeBuilder<ComponentVariant> builder)
    {
        builder.ToTable("component_variants");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(v => v.ComponentId)
            .HasColumnName("component_id")
            .IsRequired();

        builder.Property(v => v.TechnologyId)
            .HasColumnName("technology_id")
            .IsRequired();

        builder.Property(v => v.FrameworkVersion)
            .HasColumnName("framework_version")
            .HasMaxLength(ComponentVariant.FrameworkVersionMaxLength)
            .IsRequired();

        builder.Property(v => v.EntryPath)
            .HasColumnName("entry_path")
            .HasMaxLength(CatalogText.FilePathMaxLength)
            .IsRequired();

        builder.Property(v => v.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(v => v.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.Ignore(v => v.HasEntryFile);

        builder.HasOne<Technology>()
            .WithMany()
            .HasForeignKey(v => v.TechnologyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(v => v.Files)
            .WithOne()
            .HasForeignKey(f => f.VariantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(v => v.Previews)
            .WithOne()
            .HasForeignKey(p => p.VariantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(v => v.Files).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(v => v.Previews).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(v => new { v.ComponentId, v.TechnologyId }).IsUnique();
        builder.HasIndex(v => v.TechnologyId);
    }
}
