using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Tags.DataTransfer.Request;
using GoArchUI.Core.App.Tags.DataTransfer.Response;
using GoArchUI.Core.App.Tags.Service.Interface;
using GoArchUI.Core.Domain.Tags.Command;
using GoArchUI.Core.Domain.Tags.Entity;
using GoArchUI.Core.Domain.Tags.Interfaces.Service;
using MapsterMapper;

namespace GoArchUI.Core.App.Tags.Service;

/// <summary>
/// Tag use cases: maps requests to domain commands, delegates the rules to <see cref="ITagService"/>
/// and owns the transaction — the domain service never commits.
/// </summary>
public class TagAppService(
    ITagService tagService,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider timeProvider) : ITagAppService
{
    public async Task<TagResponse> CreateAsync(CreateTagRequest request, CancellationToken cancellationToken)
    {
        Tag tag = await tagService.Create(mapper.Map<CreateTagCommand>(request), timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<TagResponse>(tag);
    }
}
