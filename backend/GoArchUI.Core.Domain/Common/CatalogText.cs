using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GoArchUI.Core.Domain.Common;

public static class CatalogText
{
    /// <summary>Lowercase letters and digits in words separated by single hyphens. Mirrored by the CHECK constraints.</summary>
    public const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    public const int FilePathMaxLength = 255;

    private static readonly Regex SlugRegex = new(SlugPattern, RegexOptions.Compiled);

    /// <summary>Anything a slug cannot hold; each run becomes a single hyphen.</summary>
    private static readonly Regex SlugInvalidRunRegex = new("[^a-z0-9]+", RegexOptions.Compiled);

    private static readonly Regex RepeatedSlashRegex = new("/{2,}", RegexOptions.Compiled);

    /// <summary>Trimmed text between <paramref name="min"/> and <paramref name="max"/> characters.</summary>
    public static string Required(string value, string field, int min, int max)
    {
        string trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length < min || trimmed.Length > max)
            throw new ArgumentException($"{field} must be between {min} and {max} characters long.", field);
        return trimmed;
    }

    /// <summary>Trimmed text up to <paramref name="max"/> characters; blank becomes null.</summary>
    public static string Optional(string value, string field, int max)
    {
        string trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed)) return null;
        if (trimmed.Length > max)
            throw new ArgumentException($"{field} cannot exceed {max} characters.", field);
        return trimmed;
    }

    /// <summary>Lowercased slug, validated against <see cref="SlugPattern"/>.</summary>
    public static string Slug(string value, string field, int min, int max)
    {
        string slug = Required(value, field, min, max).ToLowerInvariant();
        if (!SlugRegex.IsMatch(slug))
            throw new ArgumentException($"{field} can only contain lowercase letters and digits separated by single hyphens.", field);
        return slug;
    }

    /// <summary>
    /// Free text to slug: accents removed, lowercase, every run of other characters turned into one
    /// hyphen, no hyphen at either end. Can return an empty string (e.g. for "!!!").
    /// </summary>
    public static string Slugify(string value)
    {
        string decomposed = (value ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        string withoutAccents = new(decomposed
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray());

        return SlugInvalidRunRegex.Replace(withoutAccents, "-").Trim('-');
    }

    /// <summary>
    /// Relative path of a source file, with <c>/</c> separators: backslashes become slashes, leading
    /// <c>./</c> and repeated slashes are dropped. Rejects absolute paths, <c>.</c>/<c>..</c> or empty
    /// segments, control characters and anything over <see cref="FilePathMaxLength"/> characters.
    /// </summary>
    public static string FilePath(string value)
    {
        string path = (value ?? string.Empty).Trim().Replace('\\', '/');
        while (path.StartsWith("./", StringComparison.Ordinal))
            path = path[2..];
        path = RepeatedSlashRegex.Replace(path, "/");

        if (path.Length == 0 || path.Length > FilePathMaxLength
            || path.StartsWith('/')
            || path.Any(char.IsControl)
            || path.Split('/').Any(segment => segment is "" or "." or ".."))
            throw new ArgumentException("Invalid file path.", nameof(value));

        return path;
    }
}
