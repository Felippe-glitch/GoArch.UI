using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Interfaces.Service;
using GoArchUI.Core.Domain.ComponentVariants.Command;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Interfaces.Service;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Interfaces.Service;

namespace GoArchUI.Core.Domain.ComponentVariants.Service;

/// <summary>
/// Variants change only through <c>IComponentService.BeginEdit</c> (a published component goes back to
/// draft), and every change touches the component.
/// </summary>
public class ComponentVariantService(IComponentService componentService, ITechnologyService technologyService) : IComponentVariantService
{
    public ComponentVariant Validate(Component component, Guid variantId)
        => component.Variants.SingleOrDefault(v => v.Id == variantId)
           ?? throw new EntityNotFoundException(nameof(ComponentVariant), variantId.ToString());

    public async Task<ComponentVariant> Add(Guid componentId, AddComponentVariantCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await componentService.BeginEdit(componentId, cancellationToken);
        Technology technology = await technologyService.ValidateBySlug(command.TechnologySlug, cancellationToken);

        if (!technology.IsActive)
            throw new BusinessRuleException($"Technology {technology.Name} does not accept components.");
        if (component.Variants.Any(v => v.TechnologyId == technology.Id))
            throw new BusinessRuleException($"The component already has a {technology.Name} version.");

        ComponentVariant variant = new(component.Id, technology.Id, command.FrameworkVersion, command.EntryPath, utcNow);
        component.AddVariant(variant);
        component.Touch(utcNow);

        return variant;
    }

    public async Task<ComponentVariant> Edit(Guid componentId, Guid variantId, EditComponentVariantCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await componentService.BeginEdit(componentId, cancellationToken);
        ComponentVariant variant = Validate(component, variantId);

        if (command.FrameworkVersion is not null)
            variant.SetFrameworkVersion(command.FrameworkVersion);
        if (command.EntryPath is not null)
            variant.SetEntryPath(command.EntryPath);
        variant.Touch(utcNow);
        component.Touch(utcNow);

        return variant;
    }

    public async Task Remove(Guid componentId, Guid variantId, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await componentService.BeginEdit(componentId, cancellationToken);

        component.RemoveVariant(Validate(component, variantId));
        component.Touch(utcNow);
    }
}
