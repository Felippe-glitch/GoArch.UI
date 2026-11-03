namespace GoArchUI.Core.Domain.ComponentVariants.Command;

public class AddComponentVariantCommand
{
    public string TechnologySlug { get; set; }
    public string FrameworkVersion { get; set; }
    public string EntryPath { get; set; }
}
