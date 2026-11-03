using System.Linq;
using GoArchUI.Core.App.Components.DataTransfer.Request;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.Components.Command;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Repository.Filters;
using GoArchUI.Core.Domain.Components.Repository.Projections;
using Mapster;

namespace GoArchUI.Core.App.Components.Profile;

public class ComponentProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // The author comes from the authenticated caller, never from the body.
        config.NewConfig<CreateComponentRequest, CreateComponentCommand>()
            .Ignore(dest => dest.AuthorId);

        config.NewConfig<EditComponentRequest, EditComponentCommand>();

        config.NewConfig<SetComponentTagsRequest, SetComponentTagsCommand>();

        config.NewConfig<RejectComponentRequest, RejectComponentCommand>();

        config.NewConfig<ListComponentsRequest, ListComponentsFilter>();

        config.NewConfig<Component, ComponentResponse>()
            .Map(dest => dest.TagIds, src => src.Tags.Select(t => t.TagId).ToList());

        config.NewConfig<CatalogRef, CatalogRefResponse>();

        config.NewConfig<ComponentSummary, ComponentListItemResponse>();

        config.NewConfig<ComponentSummary, ModerationQueueItemResponse>();

        config.NewConfig<ComponentDetails, ComponentDetailsResponse>();

        config.NewConfig<ComponentVariantDetails, ComponentVariantDetailsResponse>();

        config.NewConfig<ComponentFileDetails, ComponentFileDetailsResponse>();

        config.NewConfig<ComponentPreviewDetails, ComponentPreviewDetailsResponse>();

        config.NewConfig<PaginatedResult<ComponentSummary>, PaginatedResponse<ComponentListItemResponse>>()
            .Map(dest => dest.Page, src => src.PageNumber)
            .Map(dest => dest.Total, src => src.TotalItems);

        config.NewConfig<PaginatedResult<ComponentSummary>, PaginatedResponse<ModerationQueueItemResponse>>()
            .Map(dest => dest.Page, src => src.PageNumber)
            .Map(dest => dest.Total, src => src.TotalItems);
    }
}
