using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Users.Repository.Filters;

public class ListUsersFilter
{
    public UserStatus? Status { get; set; }
    public UserRole? Role { get; set; }
}
