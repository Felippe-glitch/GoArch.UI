using System;

namespace GoArchUI.Core.App.ComponentFiles.DataTransfer.Response;

public record ComponentFileResponse
{
    public Guid Id { get; init; }
    public string Path { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public int SizeBytes { get; init; }
    public DateTime UpdatedAt { get; init; }
}
