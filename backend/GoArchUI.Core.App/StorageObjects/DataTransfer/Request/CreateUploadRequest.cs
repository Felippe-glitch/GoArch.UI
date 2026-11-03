using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.StorageObjects.Entity;

namespace GoArchUI.Core.App.StorageObjects.DataTransfer.Request;

/// <summary>
/// A file the browser is about to send straight to the bucket. Format checks only; the domain decides
/// which purposes, types, extensions and sizes are accepted.
/// </summary>
public class CreateUploadRequest
{
    /// <summary>What the file is for. Only "previews" for now.</summary>
    [Required, MinLength(StorageObject.PurposeMinLength), MaxLength(StorageObject.PurposeMaxLength)]
    public string Purpose { get; set; }

    /// <summary>image/png, image/jpeg, image/webp, image/gif, video/mp4 or video/webm.</summary>
    [Required, MaxLength(StorageObject.ContentTypeMaxLength)]
    public string ContentType { get; set; }

    /// <summary>Exact size of the file: the confirmation refuses the upload if the bucket reports another.</summary>
    [Range(1, long.MaxValue)]
    public long SizeBytes { get; set; }

    /// <summary>With the dot and matching the content type, e.g. ".webp".</summary>
    [Required, MaxLength(11)]
    public string Extension { get; set; }
}
