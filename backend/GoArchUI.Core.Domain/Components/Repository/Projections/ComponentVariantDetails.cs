using GoArchUI.Core.Domain.Technologies.Enums;

namespace GoArchUI.Core.Domain.Components.Repository.Projections;

public record ComponentVariantDetails
{
    public Guid Id { get; init; }
    public CatalogRef Technology { get; init; }
    public PreviewTypeEnum PreviewType { get; init; }
    /// <summary>The technology's preview provider settings (JSON), for building the sandbox.</summary>
    public string PreviewConfig { get; init; }
    public string FrameworkVersion { get; init; }
    public string EntryPath { get; init; }
    /// <summary>By path, with contents (the sandbox is built from them).</summary>
    public IReadOnlyList<ComponentFileDetails> Files { get; init; } = [];
    /// <summary>In gallery order.</summary>
    public IReadOnlyList<ComponentPreviewDetails> Previews { get; init; } = [];
}
