namespace GoArchUI.Core.Domain.Components.Command;

public class CreateComponentCommand
{
    public Guid AuthorId { get; set; }
    public string Slug { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string License { get; set; }
}
