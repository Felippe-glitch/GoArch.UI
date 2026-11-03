using System;
using System.Collections.Generic;

namespace GoArchUI.Core.App.StorageObjects.DataTransfer.Response;

/// <summary>Where and how to send the file. Then call the confirmation with <see cref="Id"/>.</summary>
public record UploadTicketResponse
{
    public Guid Id { get; init; }
    /// <summary>Send the file here with a PUT, the raw bytes as the body.</summary>
    public string UploadUrl { get; init; } = string.Empty;
    /// <summary>Headers the PUT must carry exactly as given (they are part of the signature).</summary>
    public IReadOnlyDictionary<string, string> RequiredHeaders { get; init; } = new Dictionary<string, string>();
    /// <summary>The URL stops working after this instant.</summary>
    public DateTime ExpiresAt { get; init; }
}
