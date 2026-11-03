using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Common.Storage;
using GoArchUI.Core.App.Components.DataTransfer.Request;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.App.Components.Service.Interface;
using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.Components.Command;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Interfaces.Service;
using GoArchUI.Core.Domain.Components.Repository;
using GoArchUI.Core.Domain.Components.Repository.Filters;
using GoArchUI.Core.Domain.Components.Repository.Projections;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Repository;
using MapsterMapper;

namespace GoArchUI.Core.App.Components.Service;

/// <summary>
/// Component use cases: maps requests to domain commands, delegates the rules to
/// <see cref="IComponentService"/> and owns the transaction — the domain service never commits.
/// Listings read projections straight from <see cref="IComponentRepository"/>.
/// </summary>
public class ComponentAppService(
    IComponentService componentService,
    IComponentRepository componentRepository,
    IUserRepository userRepository,
    IComponentAccess componentAccess,
    IMediaLinkFactory mediaLinks,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider timeProvider) : IComponentAppService
{
    public async Task<ComponentResponse> CreateAsync(Guid authorId, CreateComponentRequest request, CancellationToken cancellationToken)
    {
        CreateComponentCommand command = mapper.Map<CreateComponentCommand>(request);
        command.AuthorId = authorId;

        Component component = await componentService.Create(command, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(component, cancellationToken);
    }

    public async Task<ComponentResponse> GetAsync(Guid id, Guid actorId, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(id, actorId, cancellationToken);
        Component component = await componentService.Validate(id, cancellationToken);

        return await ToResponse(component, cancellationToken);
    }

    public async Task<ComponentResponse> EditAsync(Guid id, Guid actorId, EditComponentRequest request, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(id, actorId, cancellationToken);
        Component component = await componentService.Edit(id, mapper.Map<EditComponentCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(component, cancellationToken);
    }

    public async Task<ComponentResponse> SetTagsAsync(Guid id, Guid actorId, SetComponentTagsRequest request, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(id, actorId, cancellationToken);
        Component component = await componentService.SetTags(id, mapper.Map<SetComponentTagsCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(component, cancellationToken);
    }

    public async Task<ComponentResponse> SubmitAsync(Guid id, Guid actorId, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(id, actorId, cancellationToken);
        Component component = await componentService.SubmitForReview(id, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(component, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, Guid actorId, bool canDeleteAny, CancellationToken cancellationToken)
    {
        if (!canDeleteAny)
            await componentAccess.EnsureAuthor(id, actorId, cancellationToken);

        await componentService.Delete(id, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task<ComponentResponse> ApproveAsync(Guid id, Guid actorId, CancellationToken cancellationToken)
    {
        Component component = await componentService.Approve(id, actorId, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(component, cancellationToken);
    }

    public async Task<ComponentResponse> RejectAsync(Guid id, Guid actorId, RejectComponentRequest request, CancellationToken cancellationToken)
    {
        Component component = await componentService.Reject(id, actorId, mapper.Map<RejectComponentCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(component, cancellationToken);
    }

    public async Task<PaginatedResponse<ComponentListItemResponse>> ListPublishedAsync(ListComponentsRequest request, CancellationToken cancellationToken)
    {
        PaginatedResult<ComponentSummary> result = await componentRepository.ListPublishedAsync(
            mapper.Map<ListComponentsFilter>(request),
            request.Page,
            request.PageSize,
            cancellationToken);

        return mediaLinks.ForKeys().Map<PaginatedResult<ComponentSummary>, PaginatedResponse<ComponentListItemResponse>>(mapper, result);
    }

    public async Task<PaginatedResponse<ComponentListItemResponse>> ListPublishedByAuthorAsync(string username, PaginatedRequest<ComponentListItemResponse> request, CancellationToken cancellationToken)
    {
        User author = await userRepository.GetByUsernameAsync(username, cancellationToken);
        if (author is null || author.Status is UserStatusEnum.Deleted or UserStatusEnum.Suspended)
            throw new EntityNotFoundException(nameof(User), username);

        PaginatedResult<ComponentSummary> result = await componentRepository.ListPublishedAsync(
            new ListComponentsFilter { AuthorId = author.Id },
            request.Page,
            request.PageSize,
            cancellationToken);

        return mediaLinks.ForKeys().Map<PaginatedResult<ComponentSummary>, PaginatedResponse<ComponentListItemResponse>>(mapper, result);
    }

    public async Task<PaginatedResponse<ComponentListItemResponse>> ListByAuthorAsync(Guid authorId, PaginatedRequest<ComponentListItemResponse> request, CancellationToken cancellationToken)
    {
        PaginatedResult<ComponentSummary> result = await componentRepository.ListByAuthorAsync(
            authorId,
            request.Page,
            request.PageSize,
            cancellationToken);

        return mediaLinks.ForKeys().Map<PaginatedResult<ComponentSummary>, PaginatedResponse<ComponentListItemResponse>>(mapper, result);
    }

    public async Task<PaginatedResponse<ModerationQueueItemResponse>> ListPendingReviewAsync(PaginatedRequest<ModerationQueueItemResponse> request, CancellationToken cancellationToken)
    {
        PaginatedResult<ComponentSummary> result = await componentRepository.ListPendingReviewAsync(
            request.Page,
            request.PageSize,
            cancellationToken);

        return mediaLinks.ForKeys().Map<PaginatedResult<ComponentSummary>, PaginatedResponse<ModerationQueueItemResponse>>(mapper, result);
    }

    public async Task<ComponentDetailsResponse> GetPublishedBySlugAsync(string username, string slug, CancellationToken cancellationToken)
    {
        ComponentDetails details = await componentRepository.GetPublishedBySlugAsync(username, slug, cancellationToken)
                                   ?? throw new EntityNotFoundException(nameof(Component), $"{username}/{slug}");

        return mediaLinks.ForKeys().Map<ComponentDetails, ComponentDetailsResponse>(mapper, details);
    }

    public async Task<ModerationComponentDetailsResponse> GetForModerationAsync(Guid id, CancellationToken cancellationToken)
    {
        ComponentDetails details = await componentRepository.GetDetailsAsync(id, cancellationToken)
                                   ?? throw new EntityNotFoundException(nameof(Component), id.ToString());

        return mediaLinks.ForKeys().Map<ComponentDetails, ModerationComponentDetailsResponse>(mapper, details);
    }

    private async Task<ComponentResponse> ToResponse(Component component, CancellationToken cancellationToken)
    {
        MediaLinks links = await mediaLinks.ForObjectsAsync(
            component.Variants.SelectMany(v => v.Previews).Select(p => p.StorageObjectId), cancellationToken);

        return links.Map<Component, ComponentResponse>(mapper, component);
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}
