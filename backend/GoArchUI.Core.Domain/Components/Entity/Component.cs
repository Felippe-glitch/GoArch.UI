using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.ComponentTags.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Entity;

namespace GoArchUI.Core.Domain.Components.Entity;

/// <summary>
/// A component as an idea, independent of technology. Root of the catalog aggregate. Holds its data
/// and the format of each value; the business rules (status flow, limits, who may do what) live in
/// <c>ComponentService</c> and the services of its children.
/// </summary>
public class Component
{
    public virtual Guid Id { get; protected set; }
    public virtual Guid AuthorId { get; protected set; }
    /// <summary>Unique per author: the public address is <c>/u/{username}/{slug}</c>.</summary>
    public virtual string Slug { get; protected set; }
    public virtual string Title { get; protected set; }
    public virtual string Description { get; protected set; }
    /// <summary>SPDX identifier, one of <see cref="Licenses.Allowed"/>.</summary>
    public virtual string License { get; protected set; }
    public virtual ComponentStatusEnum Status { get; protected set; }
    /// <summary>Why the last review rejected it.</summary>
    public virtual string ReviewNote { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime UpdatedAt { get; protected set; }
    /// <summary>Last submission for review: orders the moderation queue.</summary>
    public virtual DateTime? SubmittedAt { get; protected set; }
    /// <summary>First publication.</summary>
    public virtual DateTime? PublishedAt { get; protected set; }

    public const int SlugMinLength = 3;
    public const int SlugMaxLength = 100;
    public const int TitleMinLength = 3;
    public const int TitleMaxLength = 150;
    public const int DescriptionMaxLength = 2000;
    public const int ReviewNoteMinLength = 3;
    public const int ReviewNoteMaxLength = 1000;

    private readonly List<ComponentVariant> _variants = [];
    private readonly List<ComponentTag> _tags = [];
    public virtual IReadOnlyCollection<ComponentVariant> Variants => _variants.AsReadOnly();
    public virtual IReadOnlyCollection<ComponentTag> Tags => _tags.AsReadOnly();

    /// <summary>
    /// Everything but a component waiting for review accepts changes. A published one goes back to
    /// draft on its first change (see <c>ComponentService.BeginEdit</c>).
    /// </summary>
    public virtual bool IsEditable => Status != ComponentStatusEnum.PendingReview;

    protected Component() { }

    public Component(Guid authorId, string slug, string title, string description, string license, DateTime utcNow)
    {
        if (authorId == Guid.Empty)
            throw new ArgumentException("Author is required.", nameof(authorId));

        Id = Guid.CreateVersion7();
        AuthorId = authorId;
        Slug = CatalogText.Slug(slug, nameof(slug), SlugMinLength, SlugMaxLength);
        SetTitle(title);
        SetDescription(description);
        SetLicense(license);
        Status = ComponentStatusEnum.Draft;
        CreatedAt = utcNow;
        UpdatedAt = utcNow;
    }

    public static string NormalizeSlug(string slug) => (slug ?? string.Empty).Trim().ToLowerInvariant();

    public virtual void SetTitle(string title)
        => Title = CatalogText.Required(title, nameof(title), TitleMinLength, TitleMaxLength);

    public virtual void SetDescription(string description)
        => Description = CatalogText.Optional(description, nameof(description), DescriptionMaxLength);

    public virtual void SetLicense(string license) => License = Licenses.Normalize(license);

    public virtual void SetStatus(ComponentStatusEnum status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Invalid status.", nameof(status));

        Status = status;
    }

    /// <summary>Null clears it.</summary>
    public virtual void SetReviewNote(string note)
        => ReviewNote = note is null ? null : CatalogText.Required(note, nameof(note), ReviewNoteMinLength, ReviewNoteMaxLength);

    public virtual void SetSubmittedAt(DateTime utcNow) => SubmittedAt = utcNow;

    public virtual void SetPublishedAt(DateTime utcNow) => PublishedAt = utcNow;

    /// <summary>
    /// Every change of the aggregate, children included, bumps it: the row is rewritten and the
    /// optimistic concurrency token (xmin) checked.
    /// </summary>
    public virtual void Touch(DateTime utcNow) => UpdatedAt = utcNow;

    // Children are created only inside the Domain (internal constructors), by their services.

    internal void AddVariant(ComponentVariant variant) => _variants.Add(variant);

    internal void RemoveVariant(ComponentVariant variant) => _variants.Remove(variant);

    internal void AddTag(ComponentTag tag) => _tags.Add(tag);

    internal void RemoveTag(ComponentTag tag) => _tags.Remove(tag);
}
