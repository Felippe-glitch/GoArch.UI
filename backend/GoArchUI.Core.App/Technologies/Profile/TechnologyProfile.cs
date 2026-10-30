using GoArchUI.Core.App.Technologies.DataTransfer.Request;
using GoArchUI.Core.App.Technologies.DataTransfer.Response;
using GoArchUI.Core.Domain.Technologies.Command;
using GoArchUI.Core.Domain.Technologies.Entity;
using Mapster;

namespace GoArchUI.Core.App.Technologies.Profile;

public class TechnologyProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<CreateTechnologyRequest, CreateTechnologyCommand>();

        config.NewConfig<EditTechnologyRequest, EditTechnologyCommand>();

        config.NewConfig<Technology, TechnologyResponse>();
    }
}
