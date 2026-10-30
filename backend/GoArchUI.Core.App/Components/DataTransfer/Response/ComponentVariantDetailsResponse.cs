using System;
using System.Collections.Generic;
using GoArchUI.Core.Domain.Technologies.Enums;

namespace GoArchUI.Core.App.Components.DataTransfer.Response;

public record ComponentVariantDetailsResponse
{
    public Guid Id { get; init; }
    public CatalogRefResponse Technology { get; init; }
    public PreviewTypeEnum PreviewType { get; init; }
    /// <summary>The technology's preview provider settings (JSON), for building the sandbox.</summary>
    public string PreviewConfig { get; init; }
    public string FrameworkVersion { get; init; } = string.Empty;
    public string EntryPath { get; init; } = string.Empty;
    /// <summary>By path.</summary>
    public IReadOnlyList<ComponentFileDetailsResponse> Files { get; init; } = [];
    /// <summary>In gallery order.</summary>
    public IReadOnlyList<ComponentPreviewDetailsResponse> Previews { get; init; } = [];
}
