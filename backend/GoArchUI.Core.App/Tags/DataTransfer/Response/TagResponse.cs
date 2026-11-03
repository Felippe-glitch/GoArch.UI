using System;

namespace GoArchUI.Core.App.Tags.DataTransfer.Response;

public record TagResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Slug { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}
