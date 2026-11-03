namespace GoArchUI.Core.Domain.ComponentVariants.Command;

/// <summary>Partial update: null fields keep their current value.</summary>
public class EditComponentVariantCommand
{
    public string FrameworkVersion { get; set; }
    public string EntryPath { get; set; }
}
