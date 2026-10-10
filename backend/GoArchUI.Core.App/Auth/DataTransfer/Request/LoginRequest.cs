using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Auth.DataTransfer.Request;

public class LoginRequest
{
    /// <summary>E-mail or username. Usernames never contain '@', which tells the two apart.</summary>
    [Required, MaxLength(User.EmailMaxLength)]
    public string Login { get; set; }

    /// <summary>Capped so an oversized body cannot make BCrypt work on megabytes of input.</summary>
    [Required, MaxLength(128)]
    public string Password { get; set; }
}
