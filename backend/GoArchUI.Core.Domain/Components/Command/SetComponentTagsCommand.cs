namespace GoArchUI.Core.Domain.Components.Command;

/// <summary>The complete tag set: tags left out are removed.</summary>
public class SetComponentTagsCommand
{
    public IReadOnlyList<string> TagSlugs { get; set; } = [];
}
