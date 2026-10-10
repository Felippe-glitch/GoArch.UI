namespace GoArchUI.Core.CrossCutting.Exceptions
{

    public class EntityNotFoundException : Exception
    {
        public EntityNotFoundException(string entity) : base($"entity {entity} not found"){}
        public EntityNotFoundException(Type entity) : base($"entity {entity.Name} not found"){}
        public EntityNotFoundException(string entity, string id) : base($"entity {entity} with id: {id} not found"){}
    }
    public class EntityDeactivatedException : Exception
    {
        public EntityDeactivatedException(string entity, string id) : base($"entity {entity} with id: {id} is deactivated"){}
    }
    public class BusinessRuleException(string rule) : Exception($"{rule}"){}

    /// <summary>
    /// Another request changed the same data between this one reading and saving it, so the save
    /// was refused instead of overwriting that change. Retrying from scratch reads the new state.
    /// </summary>
    public class ConcurrencyConflictException(Exception inner)
        : Exception("The data was changed by another request. Try again.", inner){}

    /// <summary>
    /// An external sign-in brought an e-mail that a local account holds but never confirmed. Linking
    /// would hand that account to whoever registered it (pre-account takeover), so the sign-in is
    /// refused. A distinct type so the caller can tell it apart from every other rule violation.
    /// </summary>
    public class ExternalAccountConflictException()
        : BusinessRuleException("An account with this e-mail already exists and its e-mail is not confirmed."){}

    /// <summary>
    /// An already-revoked refresh token came back: a copy of it is in someone else's hands, so every
    /// session of the user was revoked. Still a 401 to the client, with the same message as any
    /// invalid session; the distinct type only lets the caller log the incident.
    /// </summary>
    public class RefreshTokenReuseException(Guid userId) : UnauthorizedAccessException("Invalid or expired session.")
    {
        public Guid UserId { get; } = userId;
    }
}
