using GoArchUI.Core.Domain.Technologies.Command;
using GoArchUI.Core.Domain.Technologies.Entity;

namespace GoArchUI.Core.Domain.Technologies.Interfaces.Service;

public interface ITechnologyService
{
    Task<Technology> Validate(Guid id, CancellationToken cancellationToken);
    Task<Technology> ValidateBySlug(string slug, CancellationToken cancellationToken);
    /// <summary>Null when no technology has the slug.</summary>
    Task<Technology> GetBySlug(string slug, CancellationToken cancellationToken);
    Task<IReadOnlyList<Technology>> ListActive(CancellationToken cancellationToken);
    /// <summary>Administrators only (checked by the caller). The slug cannot be taken.</summary>
    Task<Technology> Create(CreateTechnologyCommand command, DateTime utcNow, CancellationToken cancellationToken);
    /// <summary>Administrators only (checked by the caller). Deactivating stops new variants, existing ones stay.</summary>
    Task<Technology> Edit(Guid id, EditTechnologyCommand command, CancellationToken cancellationToken);
}
