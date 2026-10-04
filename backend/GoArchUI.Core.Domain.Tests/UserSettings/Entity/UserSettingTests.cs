using GoArchUI.Core.Domain.Tests.Users;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.UserSettings.Entity;
using GoArchUI.Core.Domain.UserSettings.Enums;

namespace GoArchUI.Core.Domain.Tests.UserSettings.Entity;

public class UserSettingTests
{
    [Fact]
    public void NewUser_StartsWithDefaultSettings()
    {
        User user = UserFactory.Create();

        UserSetting settings = user.Settings;

        Assert.Equal(user.Id, settings.UserId);
        Assert.Equal(ThemeEnum.System, settings.Theme);
        Assert.Equal(UserSetting.DefaultLanguage, settings.Language);
        Assert.True(settings.EmailNotifications);
        Assert.True(settings.PublicProfile);
        Assert.Equal(settings.CreatedAt, settings.UpdatedAt);
    }

    [Fact]
    public void SetTheme_ChangesTheme()
    {
        UserSetting settings = UserFactory.Create().Settings;
        DateTime before = DateTime.UtcNow;

        settings.SetTheme(ThemeEnum.Dark);

        Assert.Equal(ThemeEnum.Dark, settings.Theme);
        Assert.InRange(settings.UpdatedAt, before, DateTime.UtcNow);
    }

    [Fact]
    public void SetTheme_WithUndefinedValue_ThrowsArgumentException()
    {
        UserSetting settings = UserFactory.Create().Settings;

        Assert.Throws<ArgumentException>(() => settings.SetTheme((ThemeEnum)999));
        Assert.Equal(ThemeEnum.System, settings.Theme);
    }

    [Theory]
    [InlineData(" en-US ", "en-US")]
    [InlineData("zh-Hant-TW", "zh-Hant-TW")]
    public void SetLanguage_StoresTrimmedLanguage(string language, string expected)
    {
        UserSetting settings = UserFactory.Create().Settings;

        settings.SetLanguage(language);

        Assert.Equal(expected, settings.Language);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetLanguage_WhenEmpty_ThrowsArgumentException(string? language)
    {
        UserSetting settings = UserFactory.Create().Settings;

        Assert.Throws<ArgumentException>(() => settings.SetLanguage(language));
        Assert.Equal(UserSetting.DefaultLanguage, settings.Language);
    }

    [Fact]
    public void SetLanguage_WhenTooLong_ThrowsArgumentException()
    {
        UserSetting settings = UserFactory.Create().Settings;

        Assert.Throws<ArgumentException>(() => settings.SetLanguage(new string('a', UserSetting.LanguageMaxLength + 1)));
    }

    [Fact]
    public void SetEmailNotifications_ChangesPreference()
    {
        UserSetting settings = UserFactory.Create().Settings;

        settings.SetEmailNotifications(false);

        Assert.False(settings.EmailNotifications);
    }

    [Fact]
    public void SetPublicProfile_ChangesPreference()
    {
        UserSetting settings = UserFactory.Create().Settings;

        settings.SetPublicProfile(false);

        Assert.False(settings.PublicProfile);
    }
}
