using System.Text.RegularExpressions;

using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.StorageObjects.Enums;

namespace GoArchUI.Core.Domain.StorageObjects.Entity;

/// <summary>
/// A file in object storage (Cloudflare R2). Only the key is stored, never a URL: the API builds the
/// URL when answering. The key is generated here and never uses the uploaded file's name.
/// </summary>
public class StorageObject
{
    public virtual Guid Id { get; protected set; }
    public virtual string Bucket { get; protected set; }
    /// <summary><c>{purpose}/{yyyy}/{MM}/{id}{extension}</c>, e.g. <c>previews/2026/10/0192f3a1-….webp</c>.</summary>
    public virtual string ObjectKey { get; protected set; }
    public virtual string ContentType { get; protected set; }
    public virtual long SizeBytes { get; protected set; }
    /// <summary>SHA-256 in lowercase hex, when the uploader provided one.</summary>
    public virtual string Checksum { get; protected set; }
    public virtual StorageObjectStatusEnum Status { get; protected set; }
    public virtual Guid UploadedBy { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime? ConfirmedAt { get; protected set; }

    public const int BucketMinLength = 3;
    public const int BucketMaxLength = 63;
    public const int PurposeMinLength = 2;
    public const int PurposeMaxLength = 30;
    public const int ObjectKeyMaxLength = 512;
    public const int ContentTypeMaxLength = 100;
    public const int ChecksumMaxLength = 64;

    /// <summary>
    /// Accepted uploads. SVG and HTML are left out on purpose: served from the bucket, they can run
    /// scripts.
    /// </summary>
    public static readonly IReadOnlySet<string> AllowedContentTypes = new HashSet<string>(StringComparer.Ordinal)
    {
        "image/png", "image/jpeg", "image/webp", "image/gif", "video/mp4", "video/webm",
    };

    private static readonly Regex ExtensionRegex = new(@"^\.[a-z0-9]{1,10}$", RegexOptions.Compiled);
    private static readonly Regex ChecksumRegex = new("^[0-9a-f]{64}$", RegexOptions.Compiled);

    public virtual bool IsReady => Status == StorageObjectStatusEnum.Ready;

    protected StorageObject() { }

    public StorageObject(string bucket, string purpose, string extension, string contentType,
                         long sizeBytes, Guid uploadedBy, DateTime utcNow)
    {
        if (sizeBytes <= 0)
            throw new ArgumentException("Invalid file size.", nameof(sizeBytes));
        if (uploadedBy == Guid.Empty)
            throw new ArgumentException("Uploader is required.", nameof(uploadedBy));

        string normalizedExtension = (extension ?? string.Empty).Trim().ToLowerInvariant();
        if (!ExtensionRegex.IsMatch(normalizedExtension))
            throw new ArgumentException("Invalid file extension.", nameof(extension));

        string normalizedContentType = (contentType ?? string.Empty).Trim().ToLowerInvariant();
        if (!AllowedContentTypes.Contains(normalizedContentType))
            throw new ArgumentException("Unsupported content type.", nameof(contentType));

        Id = Guid.CreateVersion7();
        Bucket = CatalogText.Required(bucket, nameof(bucket), BucketMinLength, BucketMaxLength);
        string purposeSlug = CatalogText.Slug(purpose, nameof(purpose), PurposeMinLength, PurposeMaxLength);
        ObjectKey = $"{purposeSlug}/{utcNow:yyyy}/{utcNow:MM}/{Id}{normalizedExtension}";
        ContentType = normalizedContentType;
        SizeBytes = sizeBytes;
        UploadedBy = uploadedBy;
        Status = StorageObjectStatusEnum.Pending;
        CreatedAt = utcNow;
    }

    public virtual void SetStatus(StorageObjectStatusEnum status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Invalid status.", nameof(status));

        Status = status;
    }

    /// <summary>Optional: blank becomes null; otherwise a SHA-256 in hex, stored lowercase.</summary>
    public virtual void SetChecksum(string checksum)
    {
        string normalized = string.IsNullOrWhiteSpace(checksum) ? null : checksum.Trim().ToLowerInvariant();
        if (normalized is not null && !ChecksumRegex.IsMatch(normalized))
            throw new ArgumentException("Checksum must be a SHA-256 in hex.", nameof(checksum));

        Checksum = normalized;
    }

    public virtual void SetConfirmedAt(DateTime utcNow) => ConfirmedAt = utcNow;
}
