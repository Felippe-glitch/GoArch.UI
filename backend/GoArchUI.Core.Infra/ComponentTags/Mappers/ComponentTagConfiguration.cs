using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.ComponentTags.Entity;
using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.Infra.ComponentTags.Mappers;

public class ComponentTagConfiguration : IEntityTypeConfiguration<ComponentTag>
{
    public void Configure(EntityTypeBuilder<ComponentTag> builder)
    {
        builder.ToTable("component_tags");

        builder.HasKey(ct => new { ct.ComponentId, ct.TagId });

        builder.Property(ct => ct.ComponentId)
            .HasColumnName("component_id");

        builder.Property(ct => ct.TagId)
            .HasColumnName("tag_id");

        builder.HasOne<Tag>()
            .WithMany()
            .HasForeignKey(ct => ct.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        // Components by tag (the primary key already serves lookups by component).
        builder.HasIndex(ct => ct.TagId);
    }
}
