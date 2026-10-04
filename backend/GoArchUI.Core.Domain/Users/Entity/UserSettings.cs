using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Users.Entity;

/// <summary>User preferences (1:1 with <see cref="User"/>, sharing its primary key).</summary>
public class UserSettings
{
    public const int LanguageMaxLength = 10;
    public const string DefaultLanguage = "pt-BR";

    public virtual Guid UserId { get; protected set; }
    public virtual ThemeEnum Theme { get; protected set; }
    public virtual string Language { get; protected set; }
    public virtual bool EmailNotifications { get; protected set; }
    public virtual bool PublicProfile { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime UpdatedAt { get; protected set; }

    protected UserSettings() { }

    internal UserSettings(Guid userId)
    {
        UserId = userId;
        Theme = ThemeEnum.System;
        Language = DefaultLanguage;
        EmailNotifications = true;
        PublicProfile = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public virtual void SetTheme(ThemeEnum theme)
    {
        Theme = theme;
        Touch();
    }

    public virtual void SetLanguage(string language)
    {
        string trimmed = (language ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            throw new ArgumentException("Language cannot be empty.");
        if (trimmed.Length > LanguageMaxLength)
            throw new ArgumentException($"Language cannot exceed {LanguageMaxLength} characters.");

        Language = trimmed;
        Touch();
    }

    public virtual void SetEmailNotifications(bool enabled)
    {
        EmailNotifications = enabled;
        Touch();
    }

    public virtual void SetPublicProfile(bool isPublic)
    {
        PublicProfile = isPublic;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
