using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.App.Tags.DataTransfer.Request;

/// <summary>The slug is generated again from the new name.</summary>
public class RenameTagRequest
{
    [Required, MinLength(Tag.NameMinLength), MaxLength(Tag.NameMaxLength)]
    public string Name { get; set; }
}
