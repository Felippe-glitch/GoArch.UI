using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.StorageObjects.DataTransfer.Request;
using GoArchUI.Core.App.StorageObjects.DataTransfer.Response;

namespace GoArchUI.Core.App.StorageObjects.Service.Interface;

/// <summary>Uploads go straight from the browser to the bucket; the API only signs and checks them.</summary>
public interface IStorageObjectAppService
{
    /// <summary>Records the upload as pending and returns a pre-signed PUT URL.</summary>
    Task<UploadTicketResponse> CreateUploadAsync(Guid actorId, CreateUploadRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Checks the uploaded file against what was declared and marks it ready. Only its uploader may;
    /// anyone else gets not found. A file of another size or type is deleted, row included: the upload
    /// starts over.
    /// </summary>
    Task<StorageObjectResponse> ConfirmAsync(Guid id, Guid actorId, CancellationToken cancellationToken);
}
