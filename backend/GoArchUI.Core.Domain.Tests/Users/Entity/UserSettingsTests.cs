using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Tests.Users.Entity;

public class UserSettingsTests
{
    [Fact]
    public void NewUser_StartsWithDefaultSettings()
    {
        User user = UserFactory.Create();

        UserSettings settings = user.Settings;

        Assert.Equal(user.Id, settings.UserId);
        Assert.Equal(ThemeEnum.System, settings.Theme);
        Assert.Equal(UserSettings.DefaultLanguage, settings.Language);
        Assert.True(settings.EmailNotifications);
        Assert.True(settings.PublicProfile);
        Assert.Equal(settings.CreatedAt, settings.UpdatedAt);
    }

    [Fact]
    public void SetTheme_ChangesTheme()
    {
        UserSettings settings = UserFactory.Create().Settings;
        DateTime before = DateTime.UtcNow;

        settings.SetTheme(ThemeEnum.Dark);

        Assert.Equal(ThemeEnum.Dark, settings.Theme);
        Assert.InRange(settings.UpdatedAt, before, DateTime.UtcNow);
    }

    [Theory]
    [InlineData(" en-US ", "en-US")]
    [InlineData("zh-Hant-TW", "zh-Hant-TW")]
    public void SetLanguage_StoresTrimmedLanguage(string language, string expected)
    {
        UserSettings settings = UserFactory.Create().Settings;

        settings.SetLanguage(language);

        Assert.Equal(expected, settings.Language);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetLanguage_WhenEmpty_ThrowsArgumentException(string? language)
    {
        UserSettings settings = UserFactory.Create().Settings;

        Assert.Throws<ArgumentException>(() => settings.SetLanguage(language));
        Assert.Equal(UserSettings.DefaultLanguage, settings.Language);
    }

    [Fact]
    public void SetLanguage_WhenTooLong_ThrowsArgumentException()
    {
        UserSettings settings = UserFactory.Create().Settings;

        Assert.Throws<ArgumentException>(() => settings.SetLanguage(new string('a', UserSettings.LanguageMaxLength + 1)));
    }

    [Fact]
    public void SetEmailNotifications_ChangesPreference()
    {
        UserSettings settings = UserFactory.Create().Settings;

        settings.SetEmailNotifications(false);

        Assert.False(settings.EmailNotifications);
    }

    [Fact]
    public void SetPublicProfile_ChangesPreference()
    {
        UserSettings settings = UserFactory.Create().Settings;

        settings.SetPublicProfile(false);

        Assert.False(settings.PublicProfile);
    }
}
