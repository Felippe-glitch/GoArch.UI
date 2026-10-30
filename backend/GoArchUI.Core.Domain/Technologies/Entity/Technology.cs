using System.Text.Json;

using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.Technologies.Enums;

namespace GoArchUI.Core.Domain.Technologies.Entity;

/// <summary>
/// Reference data: a technology components can be written in, and how they are previewed. Never
/// deleted; deactivated instead. Changed by administrators, through <c>TechnologyService</c>.
/// </summary>
public class Technology
{
    public virtual Guid Id { get; protected set; }
    public virtual string Slug { get; protected set; }
    public virtual string Name { get; protected set; }
    public virtual PreviewTypeEnum PreviewType { get; protected set; }
    /// <summary>Preview provider settings as JSON (jsonb), e.g. <c>{"provider":"stackblitz","template":"angular-cli"}</c>.</summary>
    public virtual string PreviewConfig { get; protected set; }
    /// <summary>Lowercase, with the leading dot: <c>.ts</c>, <c>.html</c>.</summary>
    public virtual List<string> AllowedExtensions { get; protected set; } = [];
    /// <summary>Only active technologies accept new variants.</summary>
    public virtual bool IsActive { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }

    public const int SlugMinLength = 2;
    public const int SlugMaxLength = 50;
    public const int NameMaxLength = 100;

    protected Technology() { }

    public Technology(string slug, string name, PreviewTypeEnum previewType, string previewConfigJson,
                      IEnumerable<string> allowedExtensions, bool isActive, DateTime utcNow)
    {
        Id = Guid.CreateVersion7();
        Slug = CatalogText.Slug(slug, nameof(slug), SlugMinLength, SlugMaxLength);
        SetName(name);
        SetPreviewType(previewType);
        SetPreviewConfig(previewConfigJson);
        SetAllowedExtensions(allowedExtensions);
        SetActive(isActive);
        CreatedAt = utcNow;
    }

    public static string NormalizeSlug(string slug) => (slug ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Lowercase extension of <paramref name="path"/>, with the dot, as <see cref="AllowedExtensions"/> holds them.</summary>
    public static string ExtensionOf(string path) => System.IO.Path.GetExtension(path ?? string.Empty).ToLowerInvariant();

    public virtual void SetName(string name) => Name = CatalogText.Required(name, nameof(name), 1, NameMaxLength);

    public virtual void SetPreviewType(PreviewTypeEnum previewType)
    {
        if (!Enum.IsDefined(previewType))
            throw new ArgumentException("Invalid preview type.", nameof(previewType));

        PreviewType = previewType;
    }

    /// <summary>Blank becomes null; anything else must be JSON, or PostgreSQL refuses it on save.</summary>
    public virtual void SetPreviewConfig(string previewConfigJson)
    {
        if (string.IsNullOrWhiteSpace(previewConfigJson))
        {
            PreviewConfig = null;
            return;
        }

        try
        {
            using JsonDocument _ = JsonDocument.Parse(previewConfigJson);
        }
        catch (JsonException)
        {
            throw new ArgumentException("Preview config must be valid JSON.", nameof(previewConfigJson));
        }
        PreviewConfig = previewConfigJson.Trim();
    }

    /// <summary>Blanks ignored; trimmed, lowercased, with a leading dot, without repeats. At least one.</summary>
    public virtual void SetAllowedExtensions(IEnumerable<string> allowedExtensions)
    {
        if (allowedExtensions is null)
            throw new ArgumentException("At least one file extension is required.", nameof(allowedExtensions));

        List<string> extensions = allowedExtensions
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim().ToLowerInvariant())
            .Select(e => e.StartsWith('.') ? e : "." + e)
            .Distinct()
            .ToList();
        if (extensions.Count == 0)
            throw new ArgumentException("At least one file extension is required.", nameof(allowedExtensions));

        AllowedExtensions = extensions;
    }

    public virtual void SetActive(bool isActive) => IsActive = isActive;
}
