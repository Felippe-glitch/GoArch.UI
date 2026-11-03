namespace GoArchUI.Core.App.Common.Storage;

/// <summary>An object as the bucket reports it (HEAD).</summary>
public record StoredObjectInfo(long SizeBytes, string ContentType);
