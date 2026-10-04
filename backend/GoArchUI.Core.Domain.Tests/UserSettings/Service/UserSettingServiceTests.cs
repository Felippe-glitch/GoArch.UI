using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Tests.Users;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.UserSettings.Command;
using GoArchUI.Core.Domain.UserSettings.Entity;
using GoArchUI.Core.Domain.UserSettings.Enums;
using GoArchUI.Core.Domain.UserSettings.Service;
using NSubstitute;

namespace GoArchUI.Core.Domain.Tests.UserSettings.Service;

public class UserSettingServiceTests
{
    private readonly IUserService _userService = Substitute.For<IUserService>();
    private readonly UserSettingService _service;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public UserSettingServiceTests()
    {
        _service = new UserSettingService(_userService);
    }

    private User GivenExistingUser()
    {
        User user = UserFactory.Create();
        _userService.Validate(user.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        return user;
    }

    [Fact]
    public async Task Edit_ChangesEveryFieldSent()
    {
        User user = GivenExistingUser();
        EditUserSettingCommand command = new()
        {
            Theme = ThemeEnum.Dark,
            Language = " en-US ",
            EmailNotifications = false,
            PublicProfile = false,
        };

        UserSetting settings = await _service.Edit(user.Id, command, Ct);

        Assert.Same(user.Settings, settings);
        Assert.Equal(ThemeEnum.Dark, settings.Theme);
        Assert.Equal("en-US", settings.Language);
        Assert.False(settings.EmailNotifications);
        Assert.False(settings.PublicProfile);
    }

    [Fact]
    public async Task Edit_KeepsFieldsNotSent()
    {
        User user = GivenExistingUser();

        UserSetting settings = await _service.Edit(user.Id, new EditUserSettingCommand { Theme = ThemeEnum.Light }, Ct);

        Assert.Equal(ThemeEnum.Light, settings.Theme);
        Assert.Equal(UserSetting.DefaultLanguage, settings.Language);
        Assert.True(settings.EmailNotifications);
        Assert.True(settings.PublicProfile);
    }

    [Fact]
    public async Task Edit_WithNothingSent_LeavesSettingsUntouched()
    {
        User user = GivenExistingUser();
        DateTime updatedAt = user.Settings.UpdatedAt;

        UserSetting settings = await _service.Edit(user.Id, new EditUserSettingCommand(), Ct);

        Assert.Equal(updatedAt, settings.UpdatedAt);
    }

    [Fact]
    public async Task Edit_WithBlankLanguage_ThrowsArgumentException()
    {
        User user = GivenExistingUser();

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.Edit(user.Id, new EditUserSettingCommand { Language = "   " }, Ct));
        Assert.Equal(UserSetting.DefaultLanguage, user.Settings.Language);
    }

    [Fact]
    public async Task Edit_WhenUserDoesNotExist_ThrowsEntityNotFoundException()
    {
        _userService.Validate(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<User>(new EntityNotFoundException(nameof(User))));

        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _service.Edit(Guid.NewGuid(), new EditUserSettingCommand { Theme = ThemeEnum.Dark }, Ct));
    }
}
