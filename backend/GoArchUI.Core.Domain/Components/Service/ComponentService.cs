using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Common.Events;
using GoArchUI.Core.Domain.Components.Command;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.Components.Events;
using GoArchUI.Core.Domain.Components.Interfaces.Service;
using GoArchUI.Core.Domain.Components.Repository;
using GoArchUI.Core.Domain.ComponentTags.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.Tags.Interfaces.Service;

namespace GoArchUI.Core.Domain.Components.Service;

public class ComponentService(
    IComponentRepository componentRepository,
    ITagService tagService,
    IDomainEventOutbox domainEventOutbox) : IComponentService
{
    public const int MaxTags = 10;

    public async Task<Component> Validate(Guid id, CancellationToken cancellationToken)
        => await componentRepository.GetAggregateAsync(id, cancellationToken)
           ?? throw new EntityNotFoundException(nameof(Component), id.ToString());

    public async Task<Component> BeginEdit(Guid id, CancellationToken cancellationToken)
    {
        Component component = await Validate(id, cancellationToken);
        if (!component.IsEditable)
            throw new BusinessRuleException("The component cannot be changed while it is waiting for review.");

        // A change to what is on the air is not reviewed yet: it leaves the catalog until approved
        // again. PublishedAt keeps the first publication.
        if (component.Status == ComponentStatusEnum.Published)
            component.SetStatus(ComponentStatusEnum.Draft);

        return component;
    }

    public async Task<Component> Create(CreateComponentCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = new(command.AuthorId, command.Slug, command.Title, command.Description, command.License, utcNow);

        if (await componentRepository.SlugExistsAsync(component.AuthorId, component.Slug, cancellationToken))
            throw new BusinessRuleException($"You already have a component with the slug '{component.Slug}'.");

        await componentRepository.InsertAsync(component, cancellationToken);
        return component;
    }

    public async Task<Component> Edit(Guid id, EditComponentCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await BeginEdit(id, cancellationToken);

        if (command.Title is not null)
            component.SetTitle(command.Title);
        if (command.Description is not null)
            component.SetDescription(command.Description);
        if (command.License is not null)
            component.SetLicense(command.License);
        component.Touch(utcNow);

        return component;
    }

    public async Task<Component> SetTags(Guid id, SetComponentTagsCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await BeginEdit(id, cancellationToken);

        List<Guid> tagIds = (command.TagIds ?? []).Where(tagId => tagId != Guid.Empty).Distinct().ToList();
        if (tagIds.Count > MaxTags)
            throw new BusinessRuleException($"A component can have at most {MaxTags} tags.");

        // Tags are created by administrators only: unknown ids are refused, never created here.
        await tagService.ValidateByIds(tagIds, cancellationToken);

        foreach (ComponentTag link in component.Tags.Where(t => !tagIds.Contains(t.TagId)).ToList())
            component.RemoveTag(link);
        foreach (Guid tagId in tagIds.Where(tagId => component.Tags.All(t => t.TagId != tagId)))
            component.AddTag(new ComponentTag(component.Id, tagId));
        component.Touch(utcNow);

        return component;
    }

    public async Task<Component> SubmitForReview(Guid id, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await Validate(id, cancellationToken);

        // A published component is submitted again only after a change (which made it a draft).
        if (component.Status is not (ComponentStatusEnum.Draft or ComponentStatusEnum.Rejected))
            throw new BusinessRuleException("Only drafts and rejected components can be submitted for review.");

        if (component.Variants.Count == 0)
            throw new BusinessRuleException("Add at least one version of the component before submitting it.");

        ComponentVariant incomplete = component.Variants.FirstOrDefault(v => !v.HasEntryFile);
        if (incomplete is not null)
            throw new BusinessRuleException($"The entry file '{incomplete.EntryPath}' was not uploaded.");

        component.SetStatus(ComponentStatusEnum.PendingReview);
        component.SetReviewNote(null);
        component.SetSubmittedAt(utcNow);
        component.Touch(utcNow);

        return component;
    }

    public async Task<Component> Approve(Guid id, Guid actorId, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await ValidatePendingReview(id, cancellationToken);

        if (component.AuthorId == actorId)
            throw new BusinessRuleException("You cannot approve your own component.");

        component.SetStatus(ComponentStatusEnum.Published);
        // Approvals after an edit keep the date of the first publication.
        if (component.PublishedAt is null)
            component.SetPublishedAt(utcNow);
        component.Touch(utcNow);

        return component;
    }

    public async Task<Component> Reject(Guid id, Guid actorId, RejectComponentCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await ValidatePendingReview(id, cancellationToken);

        if (component.AuthorId == actorId)
            throw new BusinessRuleException("You cannot reject your own component.");

        // Required: SetReviewNote only lets null through to clear it.
        component.SetReviewNote(command.Note ?? string.Empty);
        component.SetStatus(ComponentStatusEnum.Rejected);
        component.Touch(utcNow);

        return component;
    }

    public async Task Delete(Guid id, DateTime utcNow, CancellationToken cancellationToken)
    {
        // The whole aggregate is loaded, so EF deletes the children it tracks; the database cascades
        // (ON DELETE CASCADE) cover the same rows either way.
        Component component = await Validate(id, cancellationToken);

        await componentRepository.DeleteAsync(component, cancellationToken);
        domainEventOutbox.Enqueue(new ComponentDeleted(component.Id, component.AuthorId, utcNow));
    }

    private async Task<Component> ValidatePendingReview(Guid id, CancellationToken cancellationToken)
    {
        Component component = await Validate(id, cancellationToken);
        if (component.Status != ComponentStatusEnum.PendingReview)
            throw new BusinessRuleException("Only a component waiting for review can be approved or rejected.");

        return component;
    }
}
