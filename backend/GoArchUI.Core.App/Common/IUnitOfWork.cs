using System.Threading;
using System.Threading.Tasks;

namespace GoArchUI.Core.App.Common;

public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}
