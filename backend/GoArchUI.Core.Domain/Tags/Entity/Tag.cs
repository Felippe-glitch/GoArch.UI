using GoArchUI.Core.Domain.Common;

namespace GoArchUI.Core.Domain.Tags.Entity;

/// <summary>A label for components. Names are unique ignoring case, and the slug comes from the name.</summary>
public class Tag
{
    public virtual Guid Id { get; protected set; }
    public virtual string Name { get; protected set; }
    public virtual string Slug { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }

    public const int NameMinLength = 2;
    public const int NameMaxLength = 50;
    public const int SlugMaxLength = 50;

    protected Tag() { }

    public Tag(string name, DateTime utcNow)
    {
        Id = Guid.CreateVersion7();
        SetName(name);
        CreatedAt = utcNow;
    }

    public static string NormalizeSlug(string slug) => (slug ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Also sets <see cref="Slug"/>, derived from the name.</summary>
    public virtual void SetName(string name)
    {
        string trimmed = CatalogText.Required(name, nameof(name), NameMinLength, NameMaxLength);
        Slug = CatalogText.Slug(CatalogText.Slugify(trimmed), nameof(name), NameMinLength, SlugMaxLength);
        Name = trimmed;
    }
}
