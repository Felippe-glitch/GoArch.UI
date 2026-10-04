using System;

namespace GoArchUI.Core.Domain.Users.Command;

public class EditUserCommand
{
    public string DisplayName { get; set; }
    public string AvatarUrl { get; set; }
    public string Bio { get; set; }
    public string WebsiteUrl { get; set; }
    public string GithubUrl { get; set; }
    public string LinkedinUrl { get; set; }
}
