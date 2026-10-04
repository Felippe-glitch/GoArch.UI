using GoArchUI.Core.App.Users.DataTransfer.Response;
using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

/// <summary>Paginated user listing, optionally filtered by status and role.</summary>
public class ListUsersRequest : PaginatedRequest<UserResponse>
{
    public UserStatusEnum? Status { get; set; }
    public UserRoleEnum? Role { get; set; }

    public ListUsersRequest() : base(sortBy: "CreatedAt") { }
}
