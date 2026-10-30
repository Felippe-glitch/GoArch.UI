using System.Text;

using GoArchUI.Core.Domain.Common;

namespace GoArchUI.Core.Domain.ComponentFiles.Entity;

/// <summary>One source file of a variant, stored as UTF-8 text.</summary>
public class ComponentFile
{
    public virtual Guid Id { get; protected set; }
    public virtual Guid VariantId { get; protected set; }
    /// <summary>Relative, with <c>/</c> separators (see <see cref="CatalogText.FilePath"/>); unique within the variant.</summary>
    public virtual string Path { get; protected set; }
    public virtual string Content { get; protected set; }
    /// <summary>UTF-8 size of <see cref="Content"/>, so size limits never need the content loaded.</summary>
    public virtual int SizeBytes { get; protected set; }
    public virtual DateTime UpdatedAt { get; protected set; }

    protected ComponentFile() { }

    internal ComponentFile(Guid variantId, string path, string content, DateTime utcNow)
    {
        Id = Guid.CreateVersion7();
        VariantId = variantId;
        Path = CatalogText.FilePath(path);
        SetContent(content);
        UpdatedAt = utcNow;
    }

    public static int SizeOf(string content) => Encoding.UTF8.GetByteCount(content ?? string.Empty);

    public virtual void SetContent(string content)
    {
        if (content is null)
            throw new ArgumentException("File content is required.", nameof(content));
        // PostgreSQL text cannot hold a NUL character: refused here as bad input instead of failing on save.
        if (content.Contains('\0'))
            throw new ArgumentException("File content cannot contain NUL characters.", nameof(content));

        Content = content;
        SizeBytes = SizeOf(content);
    }

    public virtual void Touch(DateTime utcNow) => UpdatedAt = utcNow;
}
