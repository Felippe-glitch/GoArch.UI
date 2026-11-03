using System.Text.RegularExpressions;

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GoArchUI.Core.Infra.Common.Converters;

/// <summary>
/// Stores an enum as uppercase text with words split by underscores: <c>PendingReview</c> becomes
/// <c>PENDING_REVIEW</c>. Used by the catalog. The older <see cref="UpperCaseEnumConverter{TEnum}"/>
/// stays as it is (<c>LogoutEverywhere</c> → <c>LOGOUTEVERYWHERE</c>, <c>GitHub</c> → <c>GITHUB</c>),
/// since switching it would change values already stored.
/// </summary>
public class SnakeUpperCaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => ToProvider(value),
    value => FromProvider(value))
    where TEnum : struct, Enum
{
    private static readonly Regex WordBoundaryRegex = new("(?<=[a-z0-9])(?=[A-Z])", RegexOptions.Compiled);

    public static string ToProvider(TEnum value) => WordBoundaryRegex.Replace(value.ToString(), "_").ToUpperInvariant();

    public static TEnum FromProvider(string value) => Enum.Parse<TEnum>(value.Replace("_", string.Empty), ignoreCase: true);

    public static string SqlValues() => string.Join(", ", Enum.GetValues<TEnum>().Select(v => $"'{ToProvider(v)}'"));

    public static string SqlValue(TEnum value) => $"'{ToProvider(value)}'";
}
