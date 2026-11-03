using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;

namespace GoArchUI.Core.Domain.ComponentPreviews.Entity;

/// <summary>
/// An image, video or external embed shown in a variant's gallery. Images and videos point at a
/// stored file; embeds carry their https URL, never both (also a CHECK in the database).
/// </summary>
public class ComponentPreview
{
    public virtual Guid Id { get; protected set; }
    public virtual Guid VariantId { get; protected set; }
    public virtual PreviewKindEnum Kind { get; protected set; }
    /// <summary>Set for <see cref="PreviewKindEnum.Image"/> and <see cref="PreviewKindEnum.Video"/> only.</summary>
    public virtual Guid? StorageObjectId { get; protected set; }
    /// <summary>Set for <see cref="PreviewKindEnum.Embed"/> only.</summary>
    public virtual string Url { get; protected set; }
    public virtual string AltText { get; protected set; }
    public virtual int SortOrder { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }

    public const int AltTextMaxLength = 200;

    public virtual bool IsMedia => Kind is PreviewKindEnum.Image or PreviewKindEnum.Video;

    protected ComponentPreview() { }

    /// <summary>An image or video stored as <paramref name="storageObjectId"/>.</summary>
    internal ComponentPreview(Guid variantId, PreviewKindEnum kind, Guid storageObjectId, string altText, int sortOrder, DateTime utcNow)
        : this(variantId, kind, altText, sortOrder, utcNow)
    {
        if (!IsMedia)
            throw new ArgumentException("Only images and videos point at a stored file.", nameof(kind));
        if (storageObjectId == Guid.Empty)
            throw new ArgumentException("Storage object is required.", nameof(storageObjectId));

        StorageObjectId = storageObjectId;
    }

    /// <summary>An external embed.</summary>
    internal ComponentPreview(Guid variantId, Uri url, string altText, int sortOrder, DateTime utcNow)
        : this(variantId, PreviewKindEnum.Embed, altText, sortOrder, utcNow)
    {
        ArgumentNullException.ThrowIfNull(url);
        if (!url.IsAbsoluteUri || url.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("An embed must use an absolute https URL.", nameof(url));

        Url = url.AbsoluteUri;
    }

    private ComponentPreview(Guid variantId, PreviewKindEnum kind, string altText, int sortOrder, DateTime utcNow)
    {
        if (!Enum.IsDefined(kind))
            throw new ArgumentException("Invalid preview kind.", nameof(kind));

        Id = Guid.CreateVersion7();
        VariantId = variantId;
        Kind = kind;
        SetAltText(altText);
        SetSortOrder(sortOrder);
        CreatedAt = utcNow;
    }

    public virtual void SetAltText(string altText)
        => AltText = CatalogText.Optional(altText, nameof(altText), AltTextMaxLength);

    public virtual void SetSortOrder(int sortOrder)
    {
        if (sortOrder < 0)
            throw new ArgumentException("Sort order cannot be negative.", nameof(sortOrder));

        SortOrder = sortOrder;
    }
}
