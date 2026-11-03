namespace GoArchUI.Core.Domain.Components.Repository.Filters;

/// <summary>Public listing filters; each one applies only when set.</summary>
public class ListComponentsFilter
{
    /// <summary>Only components of this author.</summary>
    public Guid? AuthorId { get; set; }
    /// <summary>Part of the title, ignoring case.</summary>
    public string Search { get; set; }
    /// <summary>Only components with a variant in this technology.</summary>
    public string TechnologySlug { get; set; }
    /// <summary>Only components with every one of these tags.</summary>
    public IReadOnlyList<string> TagSlugs { get; set; }
}
