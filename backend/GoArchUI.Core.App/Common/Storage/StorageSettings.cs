using System;

namespace GoArchUI.Core.App.Common.Storage;

/// <summary>Section <c>Storage</c>. The bucket's credentials live in <c>Storage:R2</c> (Infra).</summary>
public class StorageSettings
{
    /// <summary>Public address of the bucket: a media URL is this plus "/" plus the object key.</summary>
    public string PublicBaseUrl { get; set; }

    /// <summary>How long a pre-signed upload URL stays valid.</summary>
    public int UploadUrlMinutes { get; set; } = 10;

    public bool IsValid
        => Uri.TryCreate(PublicBaseUrl, UriKind.Absolute, out Uri uri)
           && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
           && UploadUrlMinutes is >= 1 and <= 60;
}
