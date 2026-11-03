using Microsoft.EntityFrameworkCore;

using GoArchUI.Core.Domain.Tags.Entity;
using GoArchUI.Core.Domain.Tags.Repository;

namespace GoArchUI.Core.Infra.Tags.Repository;

public class TagRepository(GoArchUIDbContext context) : GenericRepository<Tag>(context), ITagRepository
{
    public async Task<IReadOnlyList<Tag>> ListAllAsync(CancellationToken cancellationToken = default)
        => await _context.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Tag>> GetBySlugsAsync(IEnumerable<string> slugs, CancellationToken cancellationToken = default)
    {
        List<string> normalized = (slugs ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(Tag.NormalizeSlug)
            .Distinct()
            .ToList();

        if (normalized.Count == 0)
            return [];

        return await _context.Tags
            .Where(t => normalized.Contains(t.Slug))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Tag>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        List<Guid> distinct = (ids ?? []).Distinct().ToList();

        if (distinct.Count == 0)
            return [];

        return await _context.Tags
            .Where(t => distinct.Contains(t.Id))
            .ToListAsync(cancellationToken);
    }

    /// <summary>lower(name) on both sides: the same expression as the unique index ux_tags_name.</summary>
    public async Task<bool> NameExistsAsync(string name, Guid? exceptId = null, CancellationToken cancellationToken = default)
    {
        string lowered = (name ?? string.Empty).Trim().ToLower();
        return await _context.Tags.AnyAsync(t => t.Name.ToLower() == lowered && t.Id != exceptId, cancellationToken);
    }
}
