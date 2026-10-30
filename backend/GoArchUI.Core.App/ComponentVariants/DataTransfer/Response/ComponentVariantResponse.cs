using System;
using System.Collections.Generic;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Response;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Response;

namespace GoArchUI.Core.App.ComponentVariants.DataTransfer.Response;

public record ComponentVariantResponse
{
    public Guid Id { get; init; }
    public Guid TechnologyId { get; init; }
    public string FrameworkVersion { get; init; } = string.Empty;
    public string EntryPath { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public IReadOnlyList<ComponentFileResponse> Files { get; init; } = [];
    public IReadOnlyList<ComponentPreviewResponse> Previews { get; init; } = [];
}
