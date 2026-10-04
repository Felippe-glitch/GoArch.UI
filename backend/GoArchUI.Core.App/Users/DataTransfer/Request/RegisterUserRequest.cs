using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

public class RegisterUserRequest
{
    public string Username { get; set; }
    public string DisplayName { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }
}
