using GoArchUI.Core.App.Users.DataTransfer.Request;
using GoArchUI.Core.App.Users.DataTransfer.Response;
using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Repository.Filters;
using Mapster;

namespace GoArchUI.Core.App.Users.Profile;

public class UserProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<RegisterUserRequest, RegisterUserCommand>()
            .Ignore(dest => dest.Role);

        config.NewConfig<EditUserRequest, EditUserCommand>();

        config.NewConfig<ChangePasswordRequest, ChangePasswordCommand>();

        config.NewConfig<ListUsersRequest, ListUsersFilter>();

        config.NewConfig<UserSettings, UserSettingsResponse>();

        config.NewConfig<User, UserResponse>();

        config.NewConfig<PaginatedResult<User>, PaginatedResponse<UserResponse>>()
            .Map(dest => dest.Page, src => src.PageNumber)
            .Map(dest => dest.Total, src => src.TotalItems);
    }
}
