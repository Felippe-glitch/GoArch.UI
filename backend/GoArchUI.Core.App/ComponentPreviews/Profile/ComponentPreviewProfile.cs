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

        config.NewConfig<ComponentPreview, ComponentPreviewResponse>();
    }
}
