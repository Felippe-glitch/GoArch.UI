using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.StorageObjects.Command;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Enums;
using GoArchUI.Core.Domain.StorageObjects.Interfaces.Service;
using GoArchUI.Core.Domain.StorageObjects.Repository;

namespace GoArchUI.Core.Domain.StorageObjects.Service;

public class StorageObjectService(IStorageObjectRepository storageObjectRepository) : IStorageObjectService
{
    public const long MaxImageBytes = 5L * 1024 * 1024;
    public const long MaxVideoBytes = 50L * 1024 * 1024;

    /// <summary>What an upload may be for: the first segment of its key.</summary>
    public static readonly IReadOnlySet<string> Purposes = new HashSet<string>(StringComparer.Ordinal) { "previews" };

    /// <summary>
    /// The extensions each accepted content type may carry. The key ends with the extension, so a
    /// mismatch would serve a video under ".png" or the other way round.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> ExtensionsByContentType =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
        {
            ["image/png"] = new HashSet<string> { ".png" },
            ["image/jpeg"] = new HashSet<string> { ".jpg", ".jpeg" },
            ["image/webp"] = new HashSet<string> { ".webp" },
            ["image/gif"] = new HashSet<string> { ".gif" },
            ["video/mp4"] = new HashSet<string> { ".mp4" },
            ["video/webm"] = new HashSet<string> { ".webm" },
        };

    public async Task<StorageObject> Validate(Guid id, CancellationToken cancellationToken)
        => await storageObjectRepository.GetAsync(id, cancellationToken)
           ?? throw new EntityNotFoundException(nameof(StorageObject), id.ToString());

    public async Task<StorageObject> Create(CreateStorageObjectCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        StorageObject storageObject = new(command.Bucket, command.Purpose, command.Extension, command.ContentType,
            command.SizeBytes, command.UploadedBy, utcNow);

        string purpose = storageObject.ObjectKey[..storageObject.ObjectKey.IndexOf('/')];
        if (!Purposes.Contains(purpose))
            throw new BusinessRuleException($"Uploads for '{purpose}' are not accepted.");

        string extension = Path.GetExtension(storageObject.ObjectKey);
        if (!ExtensionsByContentType[storageObject.ContentType].Contains(extension))
            throw new BusinessRuleException($"The extension '{extension}' does not match the content type '{storageObject.ContentType}'.");

        long maxBytes = storageObject.ContentType.StartsWith("video/", StringComparison.Ordinal) ? MaxVideoBytes : MaxImageBytes;
        if (storageObject.SizeBytes > maxBytes)
            throw new BusinessRuleException($"The file cannot exceed {maxBytes / (1024 * 1024)} MB.");

        await storageObjectRepository.InsertAsync(storageObject, cancellationToken);
        return storageObject;
    }

    public async Task<StorageObject> Confirm(Guid id, long actualSize, string actualContentType, string checksum, DateTime utcNow, CancellationToken cancellationToken)
    {
        StorageObject storageObject = await Validate(id, cancellationToken);
        if (storageObject.IsReady)
            return storageObject;

        if (actualSize != storageObject.SizeBytes)
            throw new BusinessRuleException("The uploaded file does not match the declared size.");
        if (!string.Equals(actualContentType?.Trim(), storageObject.ContentType, StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("The uploaded file does not match the declared content type.");

        storageObject.SetChecksum(checksum);
        storageObject.SetStatus(StorageObjectStatusEnum.Ready);
        storageObject.SetConfirmedAt(utcNow);
        return storageObject;
    }

    public async Task Delete(Guid id, CancellationToken cancellationToken)
    {
        StorageObject storageObject = await Validate(id, cancellationToken);

        await storageObjectRepository.DeleteAsync(storageObject, cancellationToken);
    }
}
