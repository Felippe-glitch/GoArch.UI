using GoArchUI.Core.Domain.Components.Command;
using GoArchUI.Core.Domain.Components.Entity;

namespace GoArchUI.Core.Domain.Components.Interfaces.Service;

public interface IComponentService
{
    /// <summary>The whole aggregate (variants, files, previews, tags).</summary>
    Task<Component> Validate(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Loads the aggregate for a change of any kind (data, variants, files, previews, tags). Refused
    /// while waiting for review. A published component goes back to draft: it leaves the public
    /// catalog until approved again.
    /// </summary>
    Task<Component> BeginEdit(Guid id, CancellationToken cancellationToken);

    /// <summary>A new draft. The slug cannot be taken among the author's own components.</summary>
    Task<Component> Create(CreateComponentCommand command, DateTime utcNow, CancellationToken cancellationToken);

    Task<Component> Edit(Guid id, EditComponentCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Replaces the tag set with up to <c>ComponentService.MaxTags</c> existing tags; unknown ids are refused.</summary>
    Task<Component> SetTags(Guid id, SetComponentTagsCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Drafts and rejected components only; needs at least one variant, each with its entry file uploaded.</summary>
    Task<Component> SubmitForReview(Guid id, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Publishes a component waiting for review. Its author cannot approve it.</summary>
    Task<Component> Approve(Guid id, Guid actorId, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Sends a component waiting for review back to its author, with the reason.</summary>
    Task<Component> Reject(Guid id, RejectComponentCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the component with its variants, files, previews and tag links, in any status, and
    /// records <c>ComponentDeleted</c> in the same transaction. Stored preview files are left to the
    /// cleanup job. Who may delete is checked by the caller.
    /// </summary>
    Task Delete(Guid id, DateTime utcNow, CancellationToken cancellationToken);
}
