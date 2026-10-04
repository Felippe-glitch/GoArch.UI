using System;
using GoArchUI.Core.App.UserSettings.DataTransfer.Response;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.App.Users.DataTransfer.Response;

/// <summary>User as exposed by the API. Never carries the password hash, sessions or tokens.</summary>
public record UserResponse
{
    public Guid Id { get; init; }
    public string Username { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public bool EmailVerified { get; init; }
    public string AvatarUrl { get; init; }
    public string Bio { get; init; }
    public string WebsiteUrl { get; init; }
    public string GithubUrl { get; init; }
    public string LinkedinUrl { get; init; }
    public UserStatusEnum Status { get; init; }
    public UserRoleEnum Role { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public DateTime? LastLoginAt { get; init; }
    public UserSettingResponse Settings { get; init; }
}
