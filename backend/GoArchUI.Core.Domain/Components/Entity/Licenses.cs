
namespace GoArchUI.Core.Domain.Components.Entity;

/// <summary>SPDX identifiers a component can be published under.</summary>
public static class Licenses
{
    public const int MaxLength = 50;

    /// <summary>Suggested by the interface for new components.</summary>
    public const string Default = "MIT";

    private static readonly HashSet<string> AllowedSet = new(StringComparer.OrdinalIgnoreCase)
    {
        "MIT", "Apache-2.0", "BSD-3-Clause", "ISC", "MPL-2.0", "Unlicense",
    };

    public static IReadOnlySet<string> Allowed => AllowedSet;

    /// <summary>The allowed identifier in its canonical casing ("mit" becomes "MIT").</summary>
    public static string Normalize(string license)
    {
        string trimmed = license?.Trim();
        return trimmed is not null && AllowedSet.TryGetValue(trimmed, out string canonical)
            ? canonical
            : throw new ArgumentException("Unsupported license.", nameof(license));
    }
}
