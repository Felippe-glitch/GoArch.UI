namespace GoArchUI.Core.Domain.StorageObjects.Command;

/// <summary>An upload about to start: the file is not in the bucket yet.</summary>
public class CreateStorageObjectCommand
{
    public string Bucket { get; set; }
    /// <summary>First segment of the key, e.g. "previews".</summary>
    public string Purpose { get; set; }
    /// <summary>With the dot, e.g. ".webp".</summary>
    public string Extension { get; set; }
    public string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public Guid UploadedBy { get; set; }
}
