using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.App.Tags.DataTransfer.Request;

/// <summary>The slug comes from the name; two names with the same slug ("Botão", "botao") conflict.</summary>
public class CreateTagRequest
{
    [Required, MinLength(Tag.NameMinLength), MaxLength(Tag.NameMaxLength)]
    public string Name { get; set; }
}
