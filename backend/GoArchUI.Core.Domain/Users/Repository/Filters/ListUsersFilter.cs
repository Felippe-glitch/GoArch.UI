using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Users.Repository.Filters;

public class ListUsersFilter
{
    public UserStatusEnum? Status { get; set; }
    public UserRoleEnum? Role { get; set; }
    
}
