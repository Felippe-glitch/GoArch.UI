namespace GoArchUI.Core.Infra.Settings;

/// <summary>
/// The bucket on Cloudflare R2 (the <c>Storage:R2</c> section). AccessKeyId and SecretAccessKey go in
/// user-secrets or environment variables, never in appsettings. In development <see cref="ServiceUrl"/>
/// points the same code at MinIO.
/// </summary>
public class R2Settings
{
    public string AccountId { get; set; } = string.Empty;
    public string AccessKeyId { get; set; } = string.Empty;
    public string SecretAccessKey { get; set; } = string.Empty;
    public string Bucket { get; set; } = string.Empty;

    /// <summary>"auto" on R2. Any S3-compatible server that checks it expects its own (MinIO: us-east-1).</summary>
    public string Region { get; set; } = "auto";

    /// <summary>Replaces the R2 endpoint with another S3-compatible server, e.g. MinIO.</summary>
    public string ServiceUrl { get; set; } = string.Empty;

    /// <summary>
    /// Endpoint written into the upload URLs, when the browser reaches the storage at another address
    /// than the API does (in Docker the API sees http://minio:9000, the browser http://localhost:9000).
    /// Defaults to <see cref="Endpoint"/>.
    /// </summary>
    public string PublicServiceUrl { get; set; } = string.Empty;

    public string Endpoint => string.IsNullOrWhiteSpace(ServiceUrl)
        ? $"https://{AccountId}.r2.cloudflarestorage.com"
        : ServiceUrl;

    public string UploadEndpoint => string.IsNullOrWhiteSpace(PublicServiceUrl) ? Endpoint : PublicServiceUrl;

    public bool IsValid
        => !string.IsNullOrWhiteSpace(AccessKeyId)
           && !string.IsNullOrWhiteSpace(SecretAccessKey)
           && !string.IsNullOrWhiteSpace(Bucket)
           && (!string.IsNullOrWhiteSpace(ServiceUrl) || !string.IsNullOrWhiteSpace(AccountId))
           && Uri.IsWellFormedUriString(Endpoint, UriKind.Absolute)
           && Uri.IsWellFormedUriString(UploadEndpoint, UriKind.Absolute);
}
