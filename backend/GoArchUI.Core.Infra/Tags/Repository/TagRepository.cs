using Microsoft.EntityFrameworkCore;

using GoArchUI.Core.Domain.Tags.Entity;
using GoArchUI.Core.Domain.Tags.Repository;

namespace GoArchUI.Core.Infra.Tags.Repository;

public class TagRepository(GoArchUIDbContext context) : GenericRepository<Tag>(context), ITagRepository
{
    public async Task<IReadOnlyList<Tag>> GetBySlugsAsync(IEnumerable<string> slugs, CancellationToken cancellationToken = default)
    {
        List<string> normalized = (slugs ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        if (normalized.Count == 0)
            return [];

        return await _context.Tags
            .Where(t => normalized.Contains(t.Slug))
            .ToListAsync(cancellationToken);
    }
}
