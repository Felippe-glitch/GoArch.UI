using GoArchUI.Core.App.ComponentVariants.DataTransfer.Request;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Response;
using GoArchUI.Core.Domain.ComponentVariants.Command;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using Mapster;

namespace GoArchUI.Core.App.ComponentVariants.Profile;

public class ComponentVariantProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<AddComponentVariantRequest, AddComponentVariantCommand>();

        config.NewConfig<EditComponentVariantRequest, EditComponentVariantCommand>();

        config.NewConfig<ComponentVariant, ComponentVariantResponse>();
    }
}
