using System.ComponentModel.DataAnnotations;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

public class VerifyEmailRequest
{
    /// <summary>The <c>token</c> parameter of the link sent by e-mail.</summary>
    [Required, MaxLength(100)]
    public string Token { get; set; }
}
