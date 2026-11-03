using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Technologies.DataTransfer.Request;
using GoArchUI.Core.App.Technologies.DataTransfer.Response;

namespace GoArchUI.Core.App.Technologies.Service.Interface;

/// <summary>Creating and editing technologies is for administrators, checked by the caller.</summary>
public interface ITechnologyAppService
{
    Task<IReadOnlyList<TechnologyResponse>> ListActiveAsync(CancellationToken cancellationToken);
    Task<TechnologyResponse> GetBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<TechnologyResponse> CreateAsync(CreateTechnologyRequest request, CancellationToken cancellationToken);
    Task<TechnologyResponse> EditAsync(Guid id, EditTechnologyRequest request, CancellationToken cancellationToken);
}
