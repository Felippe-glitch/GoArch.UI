using System;
using GoArchUI.Core.Domain.StorageObjects.Enums;

namespace GoArchUI.Core.App.StorageObjects.DataTransfer.Response;

public record StorageObjectResponse
{
    public Guid Id { get; init; }
    public string ContentType { get; init; } = string.Empty;
    public long SizeBytes { get; init; }
    public StorageObjectStatusEnum Status { get; init; }
    /// <summary>Public URL of the file (the bucket is public; the key is unguessable).</summary>
    public string Url { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? ConfirmedAt { get; init; }
}
