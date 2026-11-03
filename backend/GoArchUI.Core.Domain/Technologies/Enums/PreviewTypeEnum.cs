using System.ComponentModel;

namespace GoArchUI.Core.Domain.Technologies.Enums;

/// <summary>How a technology's components are shown running.</summary>
public enum PreviewTypeEnum
{
    /// <summary>Built in a web sandbox from the variant's own files (no preview row is stored).</summary>
    [Description("Web sandbox")]
    SandboxWeb = 0,

    [Description("External embed")]
    ExternalEmbed = 1,

    [Description("Static media")]
    StaticMedia = 2,
}
