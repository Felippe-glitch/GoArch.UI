using System.ComponentModel;

namespace GoArchUI.Core.Domain.StorageObjects.Enums;

public enum StorageObjectStatusEnum
{
    /// <summary>Upload URL issued; the file may not be in the bucket yet.</summary>
    [Description("Pending")]
    Pending = 0,

    /// <summary>Upload confirmed against the bucket.</summary>
    [Description("Ready")]
    Ready = 1,
}
