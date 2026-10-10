using System.Threading;
using System.Threading.Tasks;

namespace GoArchUI.Core.App.Common;

public interface IUnitOfWork
{
    /// <summary>
    /// Saves every pending change in one transaction. Throws
    /// <c>ConcurrencyConflictException</c> when another request changed the same data first.
    /// </summary>
    Task CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets every loaded entity and pending change, so the next reads come fresh from the
    /// database. For retrying a use case after a concurrency conflict.
    /// </summary>
    void Discard();
}
