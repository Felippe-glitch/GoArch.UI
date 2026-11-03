namespace GoArchUI.Core.Jobs.StorageObjects;

/// <summary>The <c>Storage:Cleanup</c> section.</summary>
public class StorageCleanupSettings
{
    public int IntervalMinutes { get; set; } = 60;

    /// <summary>Objects read per query; each one is then deleted on its own.</summary>
    public int BatchSize { get; set; } = 100;

    /// <summary>Uploads never confirmed are dropped after this long (the URL expired long before).</summary>
    public int PendingHours { get; set; } = 24;

    /// <summary>Confirmed objects no preview references are dropped once confirmed this long ago.</summary>
    public int UnreferencedDays { get; set; } = 7;
}
