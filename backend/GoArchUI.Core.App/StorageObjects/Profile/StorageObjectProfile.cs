using GoArchUI.Core.App.Common.Storage;
using GoArchUI.Core.App.StorageObjects.DataTransfer.Request;
using GoArchUI.Core.App.StorageObjects.DataTransfer.Response;
using GoArchUI.Core.Domain.StorageObjects.Command;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using Mapster;

namespace GoArchUI.Core.App.StorageObjects.Profile;

public class StorageObjectProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // The bucket comes from configuration and the uploader from the authenticated caller.
        config.NewConfig<CreateUploadRequest, CreateStorageObjectCommand>()
            .Ignore(dest => dest.Bucket)
            .Ignore(dest => dest.UploadedBy);

        config.NewConfig<StorageObject, StorageObjectResponse>()
            .Map(dest => dest.Url, src => MediaLinks.Current.UrlFor(src.ObjectKey));
    }
}
