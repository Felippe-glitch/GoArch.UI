using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Components.Command;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.Components.Interfaces.Service;
using GoArchUI.Core.Domain.Components.Repository;
using GoArchUI.Core.Domain.ComponentTags.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.Tags.Entity;
using GoArchUI.Core.Domain.Tags.Interfaces.Service;

namespace GoArchUI.Core.Domain.Components.Service;

public class ComponentService(IComponentRepository componentRepository, ITagService tagService) : IComponentService
{
    public const int MaxTags = 10;

    public async Task<Component> Validate(Guid id, CancellationToken cancellationToken)
        => await componentRepository.GetAggregateAsync(id, cancellationToken)
           ?? throw new EntityNotFoundException(nameof(Component), id.ToString());

    public async Task<Component> ValidateEditable(Guid id, CancellationToken cancellationToken)
    {
        Component component = await Validate(id, cancellationToken);
        if (!component.IsEditable)
            throw new BusinessRuleException("The component cannot be changed in its current status.");

        return component;
    }

    public async Task<Component> Create(CreateComponentCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = new(command.AuthorId, command.Slug, command.Title, command.Description, command.License, utcNow);

        if (await componentRepository.SlugExistsAsync(component.Slug, cancellationToken))
            throw new BusinessRuleException($"A component with the slug '{component.Slug}' already exists.");

        await componentRepository.InsertAsync(component, cancellationToken);
        return component;
    }

    public async Task<Component> Edit(Guid id, EditComponentCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await ValidateEditable(id, cancellationToken);

        component.SetTitle(command.Title);
        component.SetDescription(command.Description);
        component.SetLicense(command.License);
        component.Touch(utcNow);

        return component;
    }

    public async Task<Component> SetTags(Guid id, SetComponentTagsCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await ValidateEditable(id, cancellationToken);

        List<string> slugs = (command.TagSlugs ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(Tag.NormalizeSlug)
            .Distinct()
            .ToList();
        if (slugs.Count > MaxTags)
            throw new BusinessRuleException($"A component can have at most {MaxTags} tags.");

        List<Guid> tagIds = (await tagService.ValidateBySlugs(slugs, cancellationToken)).Select(t => t.Id).ToList();

        foreach (ComponentTag link in component.Tags.Where(t => !tagIds.Contains(t.TagId)).ToList())
            component.RemoveTag(link);
        foreach (Guid tagId in tagIds.Where(tagId => component.Tags.All(t => t.TagId != tagId)))
            component.AddTag(new ComponentTag(component.Id, tagId));
        component.Touch(utcNow);

        return component;
    }

    public async Task<Component> SubmitForReview(Guid id, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await ValidateEditable(id, cancellationToken);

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
        // Later approvals keep the date of the first publication.
        if (component.PublishedAt is null)
            component.SetPublishedAt(utcNow);
        component.Touch(utcNow);

        return component;
    }

    public async Task<Component> Reject(Guid id, RejectComponentCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await ValidatePendingReview(id, cancellationToken);

        // Required: SetReviewNote only lets null through to clear it.
        component.SetReviewNote(command.Note ?? string.Empty);
        component.SetStatus(ComponentStatusEnum.Rejected);
        component.Touch(utcNow);

        return component;
    }

    private async Task<Component> ValidatePendingReview(Guid id, CancellationToken cancellationToken)
    {
        Component component = await Validate(id, cancellationToken);
        if (component.Status != ComponentStatusEnum.PendingReview)
            throw new BusinessRuleException("Only a component waiting for review can be approved or rejected.");

        return component;
    }
}
