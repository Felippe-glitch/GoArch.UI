using GoArchUI.Core.Domain.Tags.Command;
using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.Domain.Tags.Interfaces.Service;

/// <summary>Tags are created and renamed by administrators only (checked by the caller).</summary>
public interface ITagService
{
    Task<Tag> Validate(Guid id, CancellationToken cancellationToken);

    /// <summary>Names are unique ignoring case, and so are the slugs generated from them ("Botão" and "botao").</summary>
    Task<Tag> Create(CreateTagCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Changes the name and regenerates the slug, under the same uniqueness rules as <see cref="Create"/>.</summary>
    Task<Tag> Rename(Guid id, RenameTagCommand command, CancellationToken cancellationToken);

    /// <summary>The database removes the tag from every component (ON DELETE CASCADE on component_tags).</summary>
    Task Delete(Guid id, CancellationToken cancellationToken);

    /// <summary>The tags with these ids. Unknown ids are a business rule violation (422), listed in the message.</summary>
    Task<IReadOnlyList<Tag>> ValidateByIds(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}
