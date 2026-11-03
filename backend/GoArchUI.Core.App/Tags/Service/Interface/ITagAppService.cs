using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Tags.DataTransfer.Request;
using GoArchUI.Core.App.Tags.DataTransfer.Response;

namespace GoArchUI.Core.App.Tags.Service.Interface;

/// <summary>Creating, renaming and deleting are for administrators (role policy in the controller).</summary>
public interface ITagAppService
{
    /// <summary>Every tag, by name.</summary>
    Task<IReadOnlyList<TagResponse>> ListAsync(CancellationToken cancellationToken);
    Task<TagResponse> CreateAsync(CreateTagRequest request, CancellationToken cancellationToken);
    Task<TagResponse> RenameAsync(Guid id, RenameTagRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
