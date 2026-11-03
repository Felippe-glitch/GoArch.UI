using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Common;

namespace GoArchUI.Core.App.ComponentFiles.DataTransfer.Request;

/// <summary>Creates the file, or replaces the one already at <see cref="Path"/>.</summary>
public class UpsertComponentFileRequest
{
    /// <summary>Relative, with "/" separators. Its extension must be one the technology accepts.</summary>
    [Required, MaxLength(CatalogText.FilePathMaxLength)]
    public string Path { get; set; }

    /// <summary>UTF-8 text. An empty file is allowed.</summary>
    [Required(AllowEmptyStrings = true)]
    public string Content { get; set; }
}
