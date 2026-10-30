using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Technologies.DataTransfer.Request;
using GoArchUI.Core.App.Technologies.DataTransfer.Response;
using GoArchUI.Core.App.Technologies.Service.Interface;
using GoArchUI.Core.Domain.Technologies.Command;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Interfaces.Service;
using MapsterMapper;

namespace GoArchUI.Core.App.Technologies.Service;

/// <summary>
/// Technology use cases: maps requests to domain commands, delegates the rules to
/// <see cref="ITechnologyService"/> and owns the transaction — the domain service never commits.
/// </summary>
public class TechnologyAppService(
    ITechnologyService technologyService,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider timeProvider) : ITechnologyAppService
{
    public async Task<IReadOnlyList<TechnologyResponse>> ListActiveAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Technology> technologies = await technologyService.ListActive(cancellationToken);

        return mapper.Map<List<TechnologyResponse>>(technologies);
    }

    public async Task<TechnologyResponse> GetBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        Technology technology = await technologyService.ValidateBySlug(slug, cancellationToken);

        return mapper.Map<TechnologyResponse>(technology);
    }

    public async Task<TechnologyResponse> CreateAsync(CreateTechnologyRequest request, CancellationToken cancellationToken)
    {
        if (request.PreviewType is null)
            throw new ArgumentException("PreviewType is required.");

        Technology technology = await technologyService.Create(
            mapper.Map<CreateTechnologyCommand>(request), timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<TechnologyResponse>(technology);
    }

    public async Task<TechnologyResponse> EditAsync(Guid id, EditTechnologyRequest request, CancellationToken cancellationToken)
    {
        if (request.PreviewType is null)
            throw new ArgumentException("PreviewType is required.");

        Technology technology = await technologyService.Edit(id, mapper.Map<EditTechnologyCommand>(request), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<TechnologyResponse>(technology);
    }
}
