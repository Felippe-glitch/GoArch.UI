using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Infra.Common.Converters;

namespace GoArchUI.Core.Infra.Components.Mappers;

public class ComponentConfiguration : IEntityTypeConfiguration<Component>
{
    public void Configure(EntityTypeBuilder<Component> builder)
    {
        builder.ToTable("components", t =>
        {
            t.HasCheckConstraint("CK_components_slug", $"slug ~ '{CatalogText.SlugPattern}'");
            t.HasCheckConstraint("CK_components_status",
                $"status IN ({SnakeUpperCaseEnumConverter<ComponentStatusEnum>.SqlValues()})");
            t.HasCheckConstraint("CK_components_published",
                $"status <> {SnakeUpperCaseEnumConverter<ComponentStatusEnum>.SqlValue(ComponentStatusEnum.Published)} OR published_at IS NOT NULL");
        });

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(c => c.AuthorId)
            .HasColumnName("author_id")
            .IsRequired();

        builder.Property(c => c.Slug)
            .HasColumnName("slug")
            .HasMaxLength(Component.SlugMaxLength)
            .IsRequired();

        builder.Property(c => c.Title)
            .HasColumnName("title")
            .HasMaxLength(Component.TitleMaxLength)
            .IsRequired();

        builder.Property(c => c.Description)
            .HasColumnName("description")
            .HasMaxLength(Component.DescriptionMaxLength);

        builder.Property(c => c.License)
            .HasColumnName("license")
            .HasMaxLength(Licenses.MaxLength)
            .IsRequired();

        builder.Property(c => c.Status)
            .HasColumnName("status")
            .HasConversion<SnakeUpperCaseEnumConverter<ComponentStatusEnum>>()
            .HasMaxLength(20)
            .HasDefaultValue(ComponentStatusEnum.Draft)
            .ValueGeneratedNever();

        builder.Property(c => c.ReviewNote)
            .HasColumnName("review_note")
            .HasMaxLength(Component.ReviewNoteMaxLength);

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.Property(c => c.SubmittedAt)
            .HasColumnName("submitted_at");

        builder.Property(c => c.PublishedAt)
            .HasColumnName("published_at");

        // Same token as user_sessions: PostgreSQL's system column xmin, which changes on every UPDATE.
        // Every edit of the aggregate (children included) bumps updated_at, so the component row is
        // always rewritten and two tabs of the author, or the author and a moderator, cannot
        // silently overwrite each other.
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();

        builder.Ignore(c => c.IsEditable);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(c => c.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.Variants)
            .WithOne()
            .HasForeignKey(v => v.ComponentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Tags)
            .WithOne()
            .HasForeignKey(t => t.ComponentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(c => c.Variants).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(c => c.Tags).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Slugs are unique per author (public address /u/{username}/{slug}). Also serves lookups by
        // author_id (leading column), so no separate index on it.
        builder.HasIndex(c => new { c.AuthorId, c.Slug }).IsUnique();

        // Partial indexes: the public listing (newest first) and the moderation queue (oldest first).
        builder.HasIndex(c => c.PublishedAt)
            .HasDatabaseName("IX_components_published")
            .IsDescending()
            .HasFilter($"status = {SnakeUpperCaseEnumConverter<ComponentStatusEnum>.SqlValue(ComponentStatusEnum.Published)}");

        builder.HasIndex(c => c.SubmittedAt)
            .HasDatabaseName("IX_components_pending")
            .HasFilter($"status = {SnakeUpperCaseEnumConverter<ComponentStatusEnum>.SqlValue(ComponentStatusEnum.PendingReview)}");
    }
}
