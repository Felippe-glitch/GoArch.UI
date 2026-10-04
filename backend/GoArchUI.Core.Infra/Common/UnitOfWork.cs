using GoArchUI.Core.App.Common;

namespace GoArchUI.Core.Infra.Common;

public class UnitOfWork(GoArchUIDbContext context) : IUnitOfWork
{
    public async Task CommitAsync(CancellationToken cancellationToken = default)
        => await context.SaveChangesAsync(cancellationToken);
}
