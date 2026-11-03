namespace GoArchUI.Core.Domain.Components.Repository.Projections;

public record ComponentFileDetails
{
    public string Path { get; init; }
    public string Content { get; init; }
    public int SizeBytes { get; init; }
}
