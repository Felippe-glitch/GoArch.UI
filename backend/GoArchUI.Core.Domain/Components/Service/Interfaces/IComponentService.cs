using GoArchUI.Core.Domain.Components.Command;
using GoArchUI.Core.Domain.Components.Entity;

namespace GoArchUI.Core.Domain.Components.Interfaces.Service;

public interface IComponentService
{
    /// <summary>The whole aggregate (variants, files, previews, tags).</summary>
    Task<Component> Validate(Guid id, CancellationToken cancellationToken);

    /// <summary><see cref="Validate"/>, and only while the component is a draft or rejected.</summary>
    Task<Component> ValidateEditable(Guid id, CancellationToken cancellationToken);

    /// <summary>A new draft. The slug cannot be taken.</summary>
    Task<Component> Create(CreateComponentCommand command, DateTime utcNow, CancellationToken cancellationToken);

    Task<Component> Edit(Guid id, EditComponentCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Replaces the tag set, up to <c>ComponentService.MaxTags</c> existing tags.</summary>
    Task<Component> SetTags(Guid id, SetComponentTagsCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Needs at least one variant, each with its entry file uploaded.</summary>
    Task<Component> SubmitForReview(Guid id, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Publishes a component waiting for review. Its author cannot approve it.</summary>
    Task<Component> Approve(Guid id, Guid actorId, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Sends a component waiting for review back to its author, with the reason.</summary>
    Task<Component> Reject(Guid id, RejectComponentCommand command, DateTime utcNow, CancellationToken cancellationToken);
}
