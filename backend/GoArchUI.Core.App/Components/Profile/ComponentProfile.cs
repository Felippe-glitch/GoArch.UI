using System.Linq;
using GoArchUI.Core.App.Common.Storage;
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

        config.NewConfig<ListComponentsRequest, ListComponentsFilter>()
            .Ignore(dest => dest.AuthorId)
            .Map(dest => dest.TechnologySlug, src => src.Technology)
            .Map(dest => dest.TagSlugs, src => src.Tags);

        config.NewConfig<Component, ComponentResponse>()
            .Map(dest => dest.TagIds, src => src.Tags.Select(t => t.TagId).ToList());

        config.NewConfig<CatalogRef, CatalogRefResponse>();

        // Media URLs come from MediaLinks, passed to the mapping by the AppService.
        config.NewConfig<ComponentSummary, ComponentListItemResponse>()
            .Map(dest => dest.CoverUrl, src => MediaLinks.Current.UrlFor(src.CoverObjectKey));

        config.NewConfig<ComponentSummary, ModerationQueueItemResponse>()
            .Map(dest => dest.CoverUrl, src => MediaLinks.Current.UrlFor(src.CoverObjectKey));

        config.NewConfig<ComponentDetails, ComponentDetailsResponse>();

        config.NewConfig<ComponentDetails, ModerationComponentDetailsResponse>();

        config.NewConfig<ComponentVariantDetails, ComponentVariantDetailsResponse>();

        config.NewConfig<ComponentFileDetails, ComponentFileDetailsResponse>();

        config.NewConfig<ComponentPreviewDetails, ComponentPreviewDetailsResponse>()
            .Map(dest => dest.MediaUrl, src => MediaLinks.Current.UrlFor(src.ObjectKey));

        config.NewConfig<PaginatedResult<ComponentSummary>, PaginatedResponse<ComponentListItemResponse>>()
            .Map(dest => dest.Page, src => src.PageNumber)
            .Map(dest => dest.Total, src => src.TotalItems);

        config.NewConfig<PaginatedResult<ComponentSummary>, PaginatedResponse<ModerationQueueItemResponse>>()
            .Map(dest => dest.Page, src => src.PageNumber)
            .Map(dest => dest.Total, src => src.TotalItems);
    }
}
