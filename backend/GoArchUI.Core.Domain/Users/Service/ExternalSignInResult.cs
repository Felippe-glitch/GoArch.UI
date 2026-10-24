using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.Domain.Users.Service;

/// <summary>Outcome of an external sign-in.</summary>
/// <param name="User">The account signed in.</param>
/// <param name="LinkedToExistingAccount">
/// True when the provider account was just linked to an account that already existed (matched by
/// e-mail). Its owner must hear about it: from now on that provider account opens their account too.
/// </param>
public sealed record ExternalSignInResult(User User, bool LinkedToExistingAccount);
