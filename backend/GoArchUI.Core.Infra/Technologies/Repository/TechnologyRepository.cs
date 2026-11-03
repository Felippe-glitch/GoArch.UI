using Microsoft.EntityFrameworkCore;

using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Repository;

namespace GoArchUI.Core.Infra.Technologies.Repository;

public class TechnologyRepository(GoArchUIDbContext context) : GenericRepository<Technology>(context), ITechnologyRepository
{
    public async Task<Technology?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        string normalized = (slug ?? string.Empty).Trim().ToLowerInvariant();
        return await _context.Technologies.SingleOrDefaultAsync(t => t.Slug == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<Technology>> ListActiveAsync(CancellationToken cancellationToken = default)
        => await _context.Technologies
            .Where(t => t.IsActive)
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);
}
