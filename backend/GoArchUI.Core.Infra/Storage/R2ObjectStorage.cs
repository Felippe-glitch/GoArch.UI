using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

using GoArchUI.Core.App.Common.Storage;
using GoArchUI.Core.Infra.Settings;

namespace GoArchUI.Core.Infra.Storage;

/// <summary>
/// <see cref="IObjectStorage"/> over the S3 API, which R2 (and MinIO) implement. Path-style addressing,
/// since neither serves the bucket as a subdomain of the endpoint.
/// </summary>
public sealed class R2ObjectStorage : IObjectStorage, IDisposable
{
    private readonly AmazonS3Client _client;
    private readonly AmazonS3Client _uploadSigner;
    private readonly Protocol _uploadProtocol;

    public string Bucket { get; }

    public R2ObjectStorage(R2Settings settings)
    {
        Bucket = settings.Bucket;
        _client = CreateClient(settings, settings.Endpoint);
        // Signing is offline: this client only computes URLs for the address the browser uses.
        _uploadSigner = CreateClient(settings, settings.UploadEndpoint);
        // The pre-signer defaults to https whatever the endpoint says; MinIO in development is http.
        _uploadProtocol = new Uri(settings.UploadEndpoint).Scheme == Uri.UriSchemeHttp ? Protocol.HTTP : Protocol.HTTPS;
    }

    public string CreateUploadUrl(string objectKey, string contentType, DateTime expiresAt)
        => _uploadSigner.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = Bucket,
            Key = objectKey,
            Verb = HttpVerb.PUT,
            ContentType = contentType,
            Expires = expiresAt,
            Protocol = _uploadProtocol,
        });

    public async Task<StoredObjectInfo?> HeadAsync(string objectKey, CancellationToken cancellationToken)
    {
        try
        {
            GetObjectMetadataResponse metadata = await _client.GetObjectMetadataAsync(Bucket, objectKey, cancellationToken);
            return new StoredObjectInfo(metadata.ContentLength, metadata.Headers.ContentType);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken)
        => await _client.DeleteObjectAsync(Bucket, objectKey, cancellationToken);

    public void Dispose()
    {
        _client.Dispose();
        _uploadSigner.Dispose();
    }

    private static AmazonS3Client CreateClient(R2Settings settings, string serviceUrl)
        => new(new BasicAWSCredentials(settings.AccessKeyId, settings.SecretAccessKey), new AmazonS3Config
        {
            ServiceURL = serviceUrl,
            ForcePathStyle = true,
            AuthenticationRegion = settings.Region,
            // The SDK now sends CRC checksums on every request by default, which R2 and MinIO don't
            // all accept; only when an operation requires one.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        });
}
