using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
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

        return mapper.Map<ComponentResponse>(component);
    }

    public async Task<ComponentResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        Component component = await componentService.Validate(id, cancellationToken);

        return mapper.Map<ComponentResponse>(component);
    }

    public async Task<ComponentResponse> EditAsync(Guid id, EditComponentRequest request, CancellationToken cancellationToken)
    {
        Component component = await componentService.Edit(id, mapper.Map<EditComponentCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentResponse>(component);
    }

    public async Task<ComponentResponse> SetTagsAsync(Guid id, SetComponentTagsRequest request, CancellationToken cancellationToken)
    {
        Component component = await componentService.SetTags(id, mapper.Map<SetComponentTagsCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentResponse>(component);
    }

    public async Task<ComponentResponse> SubmitAsync(Guid id, CancellationToken cancellationToken)
    {
        Component component = await componentService.SubmitForReview(id, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentResponse>(component);
    }

    public async Task<ComponentResponse> ApproveAsync(Guid id, Guid actorId, CancellationToken cancellationToken)
    {
        Component component = await componentService.Approve(id, actorId, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentResponse>(component);
    }

    public async Task<ComponentResponse> RejectAsync(Guid id, RejectComponentRequest request, CancellationToken cancellationToken)
    {
        Component component = await componentService.Reject(id, mapper.Map<RejectComponentCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentResponse>(component);
    }

    public async Task<PaginatedResponse<ComponentListItemResponse>> ListPublishedAsync(ListComponentsRequest request, CancellationToken cancellationToken)
    {
        PaginatedResult<ComponentSummary> result = await componentRepository.ListPublishedAsync(
            mapper.Map<ListComponentsFilter>(request),
            request.Page,
            request.PageSize,
            cancellationToken);

        return mapper.Map<PaginatedResponse<ComponentListItemResponse>>(result);
    }

    public async Task<PaginatedResponse<ComponentListItemResponse>> ListByAuthorAsync(Guid authorId, PaginatedRequest<ComponentListItemResponse> request, CancellationToken cancellationToken)
    {
        PaginatedResult<ComponentSummary> result = await componentRepository.ListByAuthorAsync(
            authorId,
            request.Page,
            request.PageSize,
            cancellationToken);

        return mapper.Map<PaginatedResponse<ComponentListItemResponse>>(result);
    }

    public async Task<PaginatedResponse<ModerationQueueItemResponse>> ListPendingReviewAsync(PaginatedRequest<ModerationQueueItemResponse> request, CancellationToken cancellationToken)
    {
        PaginatedResult<ComponentSummary> result = await componentRepository.ListPendingReviewAsync(
            request.Page,
            request.PageSize,
            cancellationToken);

        return mapper.Map<PaginatedResponse<ModerationQueueItemResponse>>(result);
    }

    public async Task<ComponentDetailsResponse> GetPublishedBySlugAsync(string username, string slug, CancellationToken cancellationToken)
    {
        ComponentDetails details = await componentRepository.GetPublishedBySlugAsync(username, slug, cancellationToken)
                                   ?? throw new EntityNotFoundException(nameof(Component), $"{username}/{slug}");

        return mapper.Map<ComponentDetailsResponse>(details);
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}
