using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Components.Entity;

namespace GoArchUI.Core.App.Components.DataTransfer.Request;

public class RejectComponentRequest
{
    /// <summary>Why the component was rejected, shown to the author.</summary>
    [Required, MinLength(Component.ReviewNoteMinLength), MaxLength(Component.ReviewNoteMaxLength)]
    public string Note { get; set; }
}
