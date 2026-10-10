using Microsoft.EntityFrameworkCore;

using GoArchUI.Core.App.Common;
using GoArchUI.Core.CrossCutting.Exceptions;

namespace GoArchUI.Core.Infra.Common;

public class UnitOfWork(GoArchUIDbContext context) : IUnitOfWork
{
    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Translated so the layers above can react without depending on EF Core.
            throw new ConcurrencyConflictException(ex);
        }
    }

    public void Discard() => context.ChangeTracker.Clear();
}
