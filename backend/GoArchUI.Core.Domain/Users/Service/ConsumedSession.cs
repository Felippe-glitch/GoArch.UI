using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.UserSessions.Entity;

namespace GoArchUI.Core.Domain.Users.Service;

/// <summary>A refresh token that passed every check, still active: the caller rotates <see cref="Session"/>.</summary>
public sealed record ConsumedSession(User User, UserSession Session);
