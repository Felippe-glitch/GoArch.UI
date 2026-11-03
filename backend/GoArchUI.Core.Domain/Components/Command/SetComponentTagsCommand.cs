namespace GoArchUI.Core.Domain.Components.Command;

/// <summary>The complete tag set, by id: tags left out are removed.</summary>
public class SetComponentTagsCommand
{
    public IReadOnlyList<Guid> TagIds { get; set; } = [];
}
