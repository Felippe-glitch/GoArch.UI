using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Common.Storage;
using GoArchUI.Core.App.StorageObjects.DataTransfer.Request;
using GoArchUI.Core.App.StorageObjects.DataTransfer.Response;
using GoArchUI.Core.App.StorageObjects.Service.Interface;
using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.StorageObjects.Command;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Interfaces.Service;
using MapsterMapper;
using Microsoft.Extensions.Options;

namespace GoArchUI.Core.App.StorageObjects.Service;

public class StorageObjectAppService(
    IStorageObjectService storageObjectService,
    IObjectStorage objectStorage,
    IMediaLinkFactory mediaLinks,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IOptions<StorageSettings> storageOptions,
    TimeProvider timeProvider) : IStorageObjectAppService
{
    private readonly StorageSettings _storage = storageOptions.Value;

    public async Task<UploadTicketResponse> CreateUploadAsync(Guid actorId, CreateUploadRequest request, CancellationToken cancellationToken)
    {
        CreateStorageObjectCommand command = mapper.Map<CreateStorageObjectCommand>(request);
        command.Bucket = objectStorage.Bucket;
        command.UploadedBy = actorId;

        DateTime now = UtcNow();
        StorageObject storageObject = await storageObjectService.Create(command, now, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        DateTime expiresAt = now.AddMinutes(_storage.UploadUrlMinutes);
        return new UploadTicketResponse
        {
            Id = storageObject.Id,
            UploadUrl = objectStorage.CreateUploadUrl(storageObject.ObjectKey, storageObject.ContentType, expiresAt),
            RequiredHeaders = new Dictionary<string, string> { ["Content-Type"] = storageObject.ContentType },
            ExpiresAt = expiresAt,
        };
    }

    public async Task<StorageObjectResponse> ConfirmAsync(Guid id, Guid actorId, CancellationToken cancellationToken)
    {
        StorageObject storageObject = await storageObjectService.Validate(id, cancellationToken);
        if (storageObject.UploadedBy != actorId)
            throw new EntityNotFoundException(nameof(StorageObject), id.ToString());

        if (!storageObject.IsReady)
        {
            StoredObjectInfo stored = await objectStorage.HeadAsync(storageObject.ObjectKey, cancellationToken)
                                      ?? throw new BusinessRuleException("The file was not uploaded yet.");
            try
            {
                await storageObjectService.Confirm(id, stored.SizeBytes, stored.ContentType, checksum: null, UtcNow(), cancellationToken);
            }
            catch (BusinessRuleException)
            {
                // The signed URL fixes the content type, not the size. The file goes before the row: a
                // pending row left without its file is removed by the cleanup job, a file left without
                // its row would never be found again.
                await objectStorage.DeleteAsync(storageObject.ObjectKey, cancellationToken);
                await storageObjectService.Delete(id, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
                throw;
            }

            await unitOfWork.CommitAsync(cancellationToken);
        }

        return mediaLinks.ForKeys().Map<StorageObject, StorageObjectResponse>(mapper, storageObject);
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}
