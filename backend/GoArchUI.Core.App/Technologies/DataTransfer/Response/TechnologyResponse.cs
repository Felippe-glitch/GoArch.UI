using System;
using System.Collections.Generic;
using GoArchUI.Core.Domain.Technologies.Enums;

namespace GoArchUI.Core.App.Technologies.DataTransfer.Response;

public record TechnologyResponse
{
    public Guid Id { get; init; }
    public string Slug { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public PreviewTypeEnum PreviewType { get; init; }
    public string PreviewConfig { get; init; }
    public IReadOnlyList<string> AllowedExtensions { get; init; } = [];
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
}
