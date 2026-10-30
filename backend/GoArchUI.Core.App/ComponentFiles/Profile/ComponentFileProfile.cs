using GoArchUI.Core.App.ComponentFiles.DataTransfer.Request;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Response;
using GoArchUI.Core.Domain.ComponentFiles.Command;
using GoArchUI.Core.Domain.ComponentFiles.Entity;
using Mapster;

namespace GoArchUI.Core.App.ComponentFiles.Profile;

public class ComponentFileProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<UpsertComponentFileRequest, UpsertComponentFileCommand>();

        config.NewConfig<ComponentFile, ComponentFileResponse>();
    }
}
