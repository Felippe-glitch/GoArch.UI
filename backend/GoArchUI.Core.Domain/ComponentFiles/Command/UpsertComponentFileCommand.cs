namespace GoArchUI.Core.Domain.ComponentFiles.Command;

/// <summary>Creates the file, or replaces the one already at <see cref="Path"/>.</summary>
public class UpsertComponentFileCommand
{
    public string Path { get; set; }
    public string Content { get; set; }
}
