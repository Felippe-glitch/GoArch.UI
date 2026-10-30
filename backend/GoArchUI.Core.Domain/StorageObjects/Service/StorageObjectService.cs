using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.StorageObjects.Command;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Enums;
using GoArchUI.Core.Domain.StorageObjects.Interfaces.Service;
using GoArchUI.Core.Domain.StorageObjects.Repository;

namespace GoArchUI.Core.Domain.StorageObjects.Service;

public class StorageObjectService(IStorageObjectRepository storageObjectRepository) : IStorageObjectService
{
    public async Task<StorageObject> Validate(Guid id, CancellationToken cancellationToken)
        => await storageObjectRepository.GetAsync(id, cancellationToken)
           ?? throw new EntityNotFoundException(nameof(StorageObject), id.ToString());

    public async Task<StorageObject> Create(CreateStorageObjectCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        StorageObject storageObject = new(command.Bucket, command.Purpose, command.Extension, command.ContentType,
            command.SizeBytes, command.UploadedBy, utcNow);

        await storageObjectRepository.InsertAsync(storageObject, cancellationToken);
        return storageObject;
    }

    public async Task<StorageObject> Confirm(Guid id, long actualSize, string checksum, DateTime utcNow, CancellationToken cancellationToken)
    {
        StorageObject storageObject = await Validate(id, cancellationToken);
        if (storageObject.IsReady)
            return storageObject;

        if (actualSize != storageObject.SizeBytes)
            throw new BusinessRuleException("The uploaded file does not match the declared size.");

        storageObject.SetChecksum(checksum);
        storageObject.SetStatus(StorageObjectStatusEnum.Ready);
        storageObject.SetConfirmedAt(utcNow);
        return storageObject;
    }
}
