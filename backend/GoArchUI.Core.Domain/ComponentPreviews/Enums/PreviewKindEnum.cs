using System.ComponentModel;

namespace GoArchUI.Core.Domain.ComponentPreviews.Enums;

public enum PreviewKindEnum
{
    [Description("Image")]
    Image = 0,

    [Description("Video")]
    Video = 1,

    [Description("Embed")]
    Embed = 2,
}
