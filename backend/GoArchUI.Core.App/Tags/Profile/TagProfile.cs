using GoArchUI.Core.App.Tags.DataTransfer.Request;
using GoArchUI.Core.App.Tags.DataTransfer.Response;
using GoArchUI.Core.Domain.Tags.Command;
using GoArchUI.Core.Domain.Tags.Entity;
using Mapster;

namespace GoArchUI.Core.App.Tags.Profile;

public class TagProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<CreateTagRequest, CreateTagCommand>();

        config.NewConfig<RenameTagRequest, RenameTagCommand>();

        config.NewConfig<Tag, TagResponse>();
    }
}
