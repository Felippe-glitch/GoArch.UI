using GoArchUI.Core.App.Common.Storage;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Request;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Response;
using GoArchUI.Core.Domain.ComponentPreviews.Command;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;
using Mapster;

namespace GoArchUI.Core.App.ComponentPreviews.Profile;

public class ComponentPreviewProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<AddMediaPreviewRequest, AddMediaPreviewCommand>();

        config.NewConfig<AddEmbedPreviewRequest, AddEmbedPreviewCommand>();

        config.NewConfig<ReorderComponentPreviewsRequest, ReorderComponentPreviewsCommand>();

        config.NewConfig<ComponentPreview, ComponentPreviewResponse>()
            .Map(dest => dest.MediaUrl, src => MediaLinks.Current.UrlFor(src.StorageObjectId))
            .Map(dest => dest.ContentType, src => MediaLinks.Current.ContentTypeOf(src.StorageObjectId));
    }
}
