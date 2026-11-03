namespace GoArchUI.Core.Domain.Components.Command;

/// <summary>Partial update: null fields keep their current value.</summary>
public class EditComponentCommand
{
    public string Title { get; set; }
    public string Description { get; set; }
    public string License { get; set; }
}
