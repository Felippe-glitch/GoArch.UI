using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.ComponentFiles.Command;
using GoArchUI.Core.Domain.ComponentFiles.Entity;
using GoArchUI.Core.Domain.ComponentFiles.Interfaces.Service;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Interfaces.Service;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Interfaces.Service;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Interfaces.Service;

namespace GoArchUI.Core.Domain.ComponentFiles.Service;

public class ComponentFileService(
    IComponentService componentService,
    IComponentVariantService componentVariantService,
    ITechnologyService technologyService) : IComponentFileService
{
    public const int MaxFiles = 30;
    public const int MaxFileBytes = 200 * 1024;
    public const int MaxTotalBytes = 1024 * 1024;

    public async Task<ComponentFile> Upsert(Guid componentId, Guid variantId, UpsertComponentFileCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await componentService.ValidateEditable(componentId, cancellationToken);
        ComponentVariant variant = componentVariantService.Validate(component, variantId);
        string path = CatalogText.FilePath(command.Path);

        Technology technology = await technologyService.Validate(variant.TechnologyId, cancellationToken);
        string extension = Technology.ExtensionOf(path);
        if (!technology.AllowedExtensions.Contains(extension))
            throw new BusinessRuleException($"{technology.Name} does not accept '{(extension.Length == 0 ? path : extension)}' files.");

        int size = ComponentFile.SizeOf(command.Content);
        if (size > MaxFileBytes)
            throw new BusinessRuleException($"File {path} exceeds {MaxFileBytes / 1024} KB.");

        ComponentFile existing = variant.Files.SingleOrDefault(f => f.Path == path);
        // A replaced file counts with its new size only.
        int otherFilesSize = variant.Files.Where(f => f != existing).Sum(f => f.SizeBytes);
        if (otherFilesSize + size > MaxTotalBytes)
            throw new BusinessRuleException($"The version exceeds the total size limit of {MaxTotalBytes / (1024 * 1024)} MB.");

        ComponentFile file = existing;
        if (file is null)
        {
            if (variant.Files.Count >= MaxFiles)
                throw new BusinessRuleException($"A version can have at most {MaxFiles} files.");

            file = new ComponentFile(variant.Id, path, command.Content, utcNow);
            variant.AddFile(file);
        }
        else
        {
            file.SetContent(command.Content);
            file.Touch(utcNow);
        }

        variant.Touch(utcNow);
        component.Touch(utcNow);
        return file;
    }

    public async Task Remove(Guid componentId, Guid variantId, string path, DateTime utcNow, CancellationToken cancellationToken)
    {
        Component component = await componentService.ValidateEditable(componentId, cancellationToken);
        ComponentVariant variant = componentVariantService.Validate(component, variantId);
        string normalized = CatalogText.FilePath(path);

        ComponentFile file = variant.Files.SingleOrDefault(f => f.Path == normalized)
                             ?? throw new EntityNotFoundException(nameof(ComponentFile), normalized);

        variant.RemoveFile(file);
        variant.Touch(utcNow);
        component.Touch(utcNow);
    }
}
