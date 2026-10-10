using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.Domain.Users.Service;

/// <summary>
/// Outcome of a registration. The client gets the same answer either way, so it cannot learn
/// whether the e-mail was already in use; only the e-mail sent to that address differs.
/// </summary>
/// <param name="User">The new account, or the existing owner of the e-mail.</param>
/// <param name="IsNewAccount">False when the e-mail already belonged to an account (nothing was created).</param>
public sealed record RegistrationResult(User User, bool IsNewAccount);
