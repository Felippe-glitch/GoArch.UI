using GoArchUI.Core.Domain.ComponentPreviews.Enums;

namespace GoArchUI.Core.Domain.ComponentPreviews.Command;

public class AddMediaPreviewCommand
{
    /// <summary><see cref="PreviewKindEnum.Image"/> or <see cref="PreviewKindEnum.Video"/>.</summary>
    public PreviewKindEnum Kind { get; set; }
    public Guid StorageObjectId { get; set; }
    public string AltText { get; set; }
}
