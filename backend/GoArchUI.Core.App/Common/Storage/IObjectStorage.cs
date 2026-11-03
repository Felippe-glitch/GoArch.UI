using System;
using System.Threading;
using System.Threading.Tasks;

namespace GoArchUI.Core.App.Common.Storage;

/// <summary>
/// The bucket the media live in (Cloudflare R2; MinIO in development). Knows keys only: public URLs
/// are built by <see cref="MediaLinks"/> from <see cref="StorageSettings.PublicBaseUrl"/>.
/// </summary>
public interface IObjectStorage
{
    /// <summary>The bucket every object is written to.</summary>
    string Bucket { get; }

    /// <summary>
    /// A pre-signed URL the browser PUTs the file to, valid until <paramref name="expiresAt"/>. The
    /// signature covers the Content-Type, so the upload must send exactly <paramref name="contentType"/>.
    /// It does not cover the size: the confirmation checks it.
    /// </summary>
    string CreateUploadUrl(string objectKey, string contentType, DateTime expiresAt);

    /// <summary>What the bucket holds under the key, or null when nothing was uploaded there.</summary>
    Task<StoredObjectInfo> HeadAsync(string objectKey, CancellationToken cancellationToken);

    /// <summary>Deleting a key that holds nothing succeeds.</summary>
    Task DeleteAsync(string objectKey, CancellationToken cancellationToken);
}
