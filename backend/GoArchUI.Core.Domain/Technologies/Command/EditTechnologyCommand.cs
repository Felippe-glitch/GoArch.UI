using GoArchUI.Core.Domain.Technologies.Enums;

namespace GoArchUI.Core.Domain.Technologies.Command;

public class EditTechnologyCommand
{
    public string Name { get; set; }
    public PreviewTypeEnum PreviewType { get; set; }
    public string PreviewConfig { get; set; }
    public IReadOnlyList<string> AllowedExtensions { get; set; } = [];
    public bool IsActive { get; set; }
}
