namespace GoArchUI.Core.Domain.ComponentPreviews.Command;

public class ReorderComponentPreviewsCommand
{
    /// <summary>Every preview id of the variant, each once, in the new order.</summary>
    public IReadOnlyList<Guid> OrderedIds { get; set; } = [];
}
