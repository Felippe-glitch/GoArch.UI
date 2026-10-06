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
    /// An already-revoked refresh token came back: a copy of it is in someone else's hands, so every
    /// session of the user was revoked. Still a 401 to the client, with the same message as any
    /// invalid session; the distinct type only lets the caller log the incident.
    /// </summary>
    public class RefreshTokenReuseException(Guid userId) : UnauthorizedAccessException("Invalid or expired session.")
    {
        public Guid UserId { get; } = userId;
    }
}
