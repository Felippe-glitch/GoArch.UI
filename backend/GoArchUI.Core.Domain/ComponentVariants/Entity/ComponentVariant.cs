using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.ComponentFiles.Entity;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;

namespace GoArchUI.Core.Domain.ComponentVariants.Entity;

/// <summary>
/// The component implemented in one technology: its source files and its media previews. A sandbox
/// preview has no row of its own; it is built from <see cref="Files"/>. Changed through
/// <c>ComponentVariantService</c>, <c>ComponentFileService</c> and <c>ComponentPreviewService</c>.
/// </summary>
public class ComponentVariant
{
    public virtual Guid Id { get; protected set; }
    public virtual Guid ComponentId { get; protected set; }
    public virtual Guid TechnologyId { get; protected set; }
    /// <summary>E.g. "20", "20.1", "19.0.0".</summary>
    public virtual string FrameworkVersion { get; protected set; }
    /// <summary>Path of the file the preview starts from.</summary>
    public virtual string EntryPath { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime UpdatedAt { get; protected set; }

    public const int FrameworkVersionMaxLength = 30;

    private readonly List<ComponentFile> _files = [];
    private readonly List<ComponentPreview> _previews = [];
    public virtual IReadOnlyCollection<ComponentFile> Files => _files.AsReadOnly();
    public virtual IReadOnlyCollection<ComponentPreview> Previews => _previews.AsReadOnly();

    public virtual bool HasEntryFile => _files.Any(f => f.Path == EntryPath);

    protected ComponentVariant() { }

    internal ComponentVariant(Guid componentId, Guid technologyId, string frameworkVersion, string entryPath, DateTime utcNow)
    {
        Id = Guid.CreateVersion7();
        ComponentId = componentId;
        TechnologyId = technologyId;
        SetFrameworkVersion(frameworkVersion);
        SetEntryPath(entryPath);
        CreatedAt = utcNow;
        UpdatedAt = utcNow;
    }

    public virtual void SetFrameworkVersion(string frameworkVersion)
        => FrameworkVersion = CatalogText.Required(frameworkVersion, nameof(frameworkVersion), 1, FrameworkVersionMaxLength);

    public virtual void SetEntryPath(string entryPath) => EntryPath = CatalogText.FilePath(entryPath);

    public virtual void Touch(DateTime utcNow) => UpdatedAt = utcNow;

    internal void AddFile(ComponentFile file) => _files.Add(file);

    internal void RemoveFile(ComponentFile file) => _files.Remove(file);

    internal void AddPreview(ComponentPreview preview) => _previews.Add(preview);

    internal void RemovePreview(ComponentPreview preview) => _previews.Remove(preview);
}
