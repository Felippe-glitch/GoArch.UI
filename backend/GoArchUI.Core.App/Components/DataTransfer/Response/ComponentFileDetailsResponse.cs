namespace GoArchUI.Core.App.Components.DataTransfer.Response;

public record ComponentFileDetailsResponse
{
    public string Path { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public int SizeBytes { get; init; }
}
