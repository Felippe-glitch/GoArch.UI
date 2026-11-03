using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Enums;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Infra.Common.Converters;

namespace GoArchUI.Core.Infra.StorageObjects.Mappers;

public class StorageObjectConfiguration : IEntityTypeConfiguration<StorageObject>
{
    public void Configure(EntityTypeBuilder<StorageObject> builder)
    {
        builder.ToTable("storage_objects", t =>
        {
            t.HasCheckConstraint("CK_storage_objects_status",
                $"status IN ({SnakeUpperCaseEnumConverter<StorageObjectStatusEnum>.SqlValues()})");
            t.HasCheckConstraint("CK_storage_objects_size", "size_bytes > 0");
            t.HasCheckConstraint("CK_storage_objects_ready",
                $"status <> {SnakeUpperCaseEnumConverter<StorageObjectStatusEnum>.SqlValue(StorageObjectStatusEnum.Ready)} OR confirmed_at IS NOT NULL");
        });

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(s => s.Bucket)
            .HasColumnName("bucket")
            .HasMaxLength(StorageObject.BucketMaxLength)
            .IsRequired();

        builder.Property(s => s.ObjectKey)
            .HasColumnName("object_key")
            .HasMaxLength(StorageObject.ObjectKeyMaxLength)
            .IsRequired();

        builder.Property(s => s.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(StorageObject.ContentTypeMaxLength)
            .IsRequired();

        builder.Property(s => s.SizeBytes)
            .HasColumnName("size_bytes")
            .IsRequired();

        builder.Property(s => s.Checksum)
            .HasColumnName("checksum")
            .HasMaxLength(StorageObject.ChecksumMaxLength);

        builder.Property(s => s.Status)
            .HasColumnName("status")
            .HasConversion<SnakeUpperCaseEnumConverter<StorageObjectStatusEnum>>()
            .HasMaxLength(20)
            .HasDefaultValue(StorageObjectStatusEnum.Pending)
            .ValueGeneratedNever();

        builder.Property(s => s.UploadedBy)
            .HasColumnName("uploaded_by")
            .IsRequired();

        builder.Property(s => s.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(s => s.ConfirmedAt)
            .HasColumnName("confirmed_at");

        builder.Ignore(s => s.IsReady);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UploadedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => new { s.Bucket, s.ObjectKey }).IsUnique();
        builder.HasIndex(s => s.UploadedBy);

        // Partial index: only what the cleanup job looks for (uploads never confirmed).
        builder.HasIndex(s => s.CreatedAt)
            .HasDatabaseName("IX_storage_objects_pending")
            .HasFilter($"status = {SnakeUpperCaseEnumConverter<StorageObjectStatusEnum>.SqlValue(StorageObjectStatusEnum.Pending)}");
    }
}
