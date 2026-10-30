using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.ComponentPreviews.Command;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;
using GoArchUI.Core.Domain.ComponentPreviews.Interfaces.Service;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Interfaces.Service;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Interfaces.Service;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Interfaces.Service;

namespace GoArchUI.Core.Domain.ComponentPreviews.Service;

public class ComponentPreviewService(
    IComponentService componentService,
    IComponentVariantService componentVariantService,
    IStorageObjectService storageObjectService) : IComponentPreviewService
{
    public const int MaxPreviews = 8;

    public async Task<ComponentPreview> AddMedia(Guid componentId, Guid variantId, AddMediaPreviewCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await componentService.ValidateEditable(componentId, cancellationToken);
        ComponentVariant variant = componentVariantService.Validate(component, variantId);

        string expectedType = command.Kind switch
        {
            PreviewKindEnum.Image => "image/",
            PreviewKindEnum.Video => "video/",
            _ => throw new ArgumentException("Only images and videos are media previews.", nameof(command)),
        };

        StorageObject storageObject = await storageObjectService.Validate(command.StorageObjectId, cancellationToken);
        if (!storageObject.IsReady)
            throw new BusinessRuleException("The file upload was not confirmed.");
        if (storageObject.UploadedBy != component.AuthorId)
            throw new BusinessRuleException("Only files uploaded by the component's author can be used.");
        if (!storageObject.ContentType.StartsWith(expectedType, StringComparison.Ordinal))
            throw new BusinessRuleException($"A {command.Kind} preview needs a {expectedType}* file.");

        return Add(component, variant,
            new ComponentPreview(variant.Id, command.Kind, storageObject.Id, command.AltText, NextSortOrder(variant), utcNow), utcNow);
    }

    public async Task<ComponentPreview> AddEmbed(Guid componentId, Guid variantId, AddEmbedPreviewCommand command, IReadOnlyCollection<string> allowedHosts, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await componentService.ValidateEditable(componentId, cancellationToken);
        ComponentVariant variant = componentVariantService.Validate(component, variantId);

        // Format first (400), then the host policy (422). On Unix "/embed" parses as an absolute
        // file:// URI with no host, so the scheme check must come before the host one.
        if (!Uri.TryCreate(command.Url?.Trim(), UriKind.Absolute, out Uri url) || url.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("An embed must use an absolute https URL.", nameof(command));
        if (allowedHosts is null || !allowedHosts.Contains(url.Host, StringComparer.OrdinalIgnoreCase))
            throw new BusinessRuleException($"Embeds from {url.Host} are not accepted.");

        return Add(component, variant,
            new ComponentPreview(variant.Id, url, command.AltText, NextSortOrder(variant), utcNow), utcNow);
    }

    public async Task Remove(Guid componentId, Guid variantId, Guid previewId, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await componentService.ValidateEditable(componentId, cancellationToken);
        ComponentVariant variant = componentVariantService.Validate(component, variantId);

        ComponentPreview preview = variant.Previews.SingleOrDefault(p => p.Id == previewId)
                                   ?? throw new EntityNotFoundException(nameof(ComponentPreview), previewId.ToString());

        variant.RemovePreview(preview);
        variant.Touch(utcNow);
        component.Touch(utcNow);
    }

    public async Task Reorder(Guid componentId, Guid variantId, ReorderComponentPreviewsCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await componentService.ValidateEditable(componentId, cancellationToken);
        ComponentVariant variant = componentVariantService.Validate(component, variantId);

        IReadOnlyList<Guid> orderedIds = command.OrderedIds ?? [];
        // Same count and every preview present means no id is repeated or foreign.
        if (orderedIds.Count != variant.Previews.Count || variant.Previews.Any(p => !orderedIds.Contains(p.Id)))
            throw new ArgumentException("The new order must list every preview of the version exactly once.", nameof(command));

        for (int i = 0; i < orderedIds.Count; i++)
            variant.Previews.Single(p => p.Id == orderedIds[i]).SetSortOrder(i);
        variant.Touch(utcNow);
        component.Touch(utcNow);
    }

    private static ComponentPreview Add(Component component, ComponentVariant variant, ComponentPreview preview, DateTime utcNow)
    {
        if (variant.Previews.Count >= MaxPreviews)
            throw new BusinessRuleException($"A version can have at most {MaxPreviews} previews.");

        variant.AddPreview(preview);
        variant.Touch(utcNow);
        component.Touch(utcNow);
        return preview;
    }

    /// <summary>After the last one.</summary>
    private static int NextSortOrder(ComponentVariant variant)
        => variant.Previews.Count == 0 ? 0 : variant.Previews.Max(p => p.SortOrder) + 1;
}
