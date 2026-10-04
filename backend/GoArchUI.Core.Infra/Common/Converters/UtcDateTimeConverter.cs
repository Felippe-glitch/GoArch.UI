using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GoArchUI.Core.Infra.Common.Converters;

/// <summary>
/// Persists <see cref="DateTime"/> in <c>timestamp without time zone</c> columns, always as UTC.
/// Npgsql refuses to write a <see cref="DateTimeKind.Utc"/> value to that column type, so the kind is
/// stripped on the way in and restored on the way out — the domain only ever sees UTC instants.
/// </summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => DateTime.SpecifyKind(value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value, DateTimeKind.Unspecified),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
{
    public const string ColumnType = "timestamp without time zone";
}
