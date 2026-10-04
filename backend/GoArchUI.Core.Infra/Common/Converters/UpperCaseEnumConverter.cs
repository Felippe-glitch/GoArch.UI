using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GoArchUI.Core.Infra.Common.Converters;

public class UpperCaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => value.ToString().ToUpperInvariant(),
    value => Enum.Parse<TEnum>(value, true))
    where TEnum : struct, Enum
{
    public static string ToProvider(TEnum value) => value.ToString().ToUpperInvariant();
}
