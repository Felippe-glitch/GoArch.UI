using Microsoft.EntityFrameworkCore;

using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.Components.Repository;
using GoArchUI.Core.Domain.Components.Repository.Filters;
using GoArchUI.Core.Domain.Components.Repository.Projections;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Infra.Components.Repository;

/// <summary>
/// Write side: the whole aggregate, for the domain services. Read side: projections only, so nothing
/// is tracked; a listing page takes four small statements (the page, then technologies, tags and
/// covers of just those ids) instead of one join multiplying rows, and none of them touches
/// component_files.
/// </summary>
public class ComponentRepository(GoArchUIDbContext context) : GenericRepository<Component>(context), IComponentRepository
{
    /// <summary>Same ceiling as <see cref="PaginatedRequest{T}"/> validates at the API.</summary>
    private const int MaxPageSize = 200;

    /// <summary>Split query: one statement per collection instead of a join multiplying files by previews by tags.</summary>
    public async Task<Component?> GetAggregateAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Components
            .Include(c => c.Tags)
            .Include(c => c.Variants).ThenInclude(v => v.Files)
            .Include(c => c.Variants).ThenInclude(v => v.Previews)
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<Guid?> GetAuthorIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Components
            .Where(c => c.Id == id)
            .Select(c => (Guid?)c.AuthorId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> SlugExistsAsync(Guid authorId, string slug, CancellationToken cancellationToken = default)
    {
        string normalized = Component.NormalizeSlug(slug);
        return await _context.Components.AnyAsync(c => c.AuthorId == authorId && c.Slug == normalized, cancellationToken);
    }

    public async Task<PaginatedResult<ComponentSummary>> ListPublishedAsync(ListComponentsFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        filter ??= new ListComponentsFilter();
        IQueryable<Component> query = PubliclyVisible(_context.Components);

        if (filter.AuthorId is Guid authorId)
            query = query.Where(c => c.AuthorId == authorId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            string pattern = $"%{EscapeLike(filter.Search.Trim())}%";
            query = query.Where(c => EF.Functions.ILike(c.Title, pattern, @"\"));
        }

        if (!string.IsNullOrWhiteSpace(filter.TechnologySlug))
        {
            string technology = Normalize(filter.TechnologySlug);
            query = query.Where(c => c.Variants.Any(v =>
                _context.Technologies.Any(t => t.Id == v.TechnologyId && t.Slug == technology)));
        }

        // Every tag must be present (AND).
        foreach (string tag in (filter.TagSlugs ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(Normalize).Distinct())
        {
            query = query.Where(c => c.Tags.Any(ct =>
                _context.Tags.Any(t => t.Id == ct.TagId && t.Slug == tag)));
        }

        // Served by the partial index IX_components_published; the id breaks ties so pages never overlap.
        return await PageAsync(query, rows => rows.OrderByDescending(r => r.PublishedAt).ThenByDescending(r => r.Id),
            page, pageSize, cancellationToken);
    }

    public async Task<PaginatedResult<ComponentSummary>> ListByAuthorAsync(Guid authorId, int page, int pageSize, CancellationToken cancellationToken = default)
        => await PageAsync(_context.Components.Where(c => c.AuthorId == authorId),
            rows => rows.OrderByDescending(r => r.UpdatedAt).ThenByDescending(r => r.Id),
            page, pageSize, cancellationToken);

    public async Task<PaginatedResult<ComponentSummary>> ListPendingReviewAsync(int page, int pageSize, CancellationToken cancellationToken = default)
        => await PageAsync(_context.Components.Where(c => c.Status == ComponentStatusEnum.PendingReview),
            // Served by the partial index IX_components_pending.
            rows => rows.OrderBy(r => r.SubmittedAt).ThenBy(r => r.Id),
            page, pageSize, cancellationToken);

    public async Task<ComponentDetails?> GetPublishedBySlugAsync(string username, string slug, CancellationToken cancellationToken = default)
    {
        string normalizedSlug = Component.NormalizeSlug(slug);
        // Usernames are stored normalized (lowercase), so this ignores case and still uses their unique index.
        string normalizedUsername = User.NormalizeUsername(username);

        return await DetailsAsync(
            from c in PubliclyVisible(_context.Components)
            join u in _context.Users on c.AuthorId equals u.Id
            where u.Username == normalizedUsername && c.Slug == normalizedSlug
            select new DetailsRow { Component = c, Author = u },
            cancellationToken);
    }

    public async Task<ComponentDetails?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        => await DetailsAsync(
            from c in _context.Components
            join u in _context.Users on c.AuthorId equals u.Id
            where c.Id == id
            select new DetailsRow { Component = c, Author = u },
            cancellationToken);

    private async Task<ComponentDetails?> DetailsAsync(IQueryable<DetailsRow> source, CancellationToken cancellationToken)
    {
        var component = await source
            .Select(r => new
            {
                r.Component.Id, r.Component.Slug, r.Component.Title, r.Component.Description, r.Component.License,
                r.Component.Status, r.Component.ReviewNote, r.Component.UpdatedAt, r.Component.SubmittedAt, r.Component.PublishedAt,
                r.Author.Username, r.Author.DisplayName, r.Author.AvatarUrl, AuthorStatus = r.Author.Status,
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (component is null)
            return null;

        var variants = await (
                from v in _context.ComponentVariants
                where v.ComponentId == component.Id
                join t in _context.Technologies on v.TechnologyId equals t.Id
                orderby v.CreatedAt, v.Id
                select new
                {
                    v.Id, v.FrameworkVersion, v.EntryPath,
                    TechnologySlug = t.Slug, TechnologyName = t.Name, t.PreviewType, t.PreviewConfig,
                })
            .ToListAsync(cancellationToken);

        List<Guid> variantIds = variants.Select(v => v.Id).ToList();

        var files = await _context.ComponentFiles
            .Where(f => variantIds.Contains(f.VariantId))
            .OrderBy(f => f.Path)
            .Select(f => new { f.VariantId, f.Path, f.Content, f.SizeBytes })
            .ToListAsync(cancellationToken);

        var previews = await (
                from p in _context.ComponentPreviews
                where variantIds.Contains(p.VariantId)
                join s in _context.StorageObjects on p.StorageObjectId equals (Guid?)s.Id into stored
                from s in stored.DefaultIfEmpty()
                orderby p.SortOrder
                select new
                {
                    p.Id, p.VariantId, p.Kind, p.Url, p.AltText, p.SortOrder,
                    ObjectKey = s != null ? s.ObjectKey : null,
                    ContentType = s != null ? s.ContentType : null,
                })
            .ToListAsync(cancellationToken);

        Dictionary<Guid, List<CatalogRef>> tags = await TagsAsync([component.Id], cancellationToken);

        return new ComponentDetails
        {
            Id = component.Id,
            Slug = component.Slug,
            Title = component.Title,
            Description = component.Description,
            License = component.License,
            Status = component.Status,
            ReviewNote = component.ReviewNote,
            AuthorUsername = component.Username,
            AuthorDisplayName = component.DisplayName,
            AuthorAvatarUrl = component.AvatarUrl,
            AuthorStatus = component.AuthorStatus,
            Tags = tags.GetValueOrDefault(component.Id) ?? [],
            UpdatedAt = component.UpdatedAt,
            SubmittedAt = component.SubmittedAt,
            PublishedAt = component.PublishedAt,
            Variants = variants.Select(v => new ComponentVariantDetails
            {
                Id = v.Id,
                Technology = new CatalogRef { Slug = v.TechnologySlug, Name = v.TechnologyName },
                PreviewType = v.PreviewType,
                PreviewConfig = v.PreviewConfig,
                FrameworkVersion = v.FrameworkVersion,
                EntryPath = v.EntryPath,
                Files = files
                    .Where(f => f.VariantId == v.Id)
                    .Select(f => new ComponentFileDetails { Path = f.Path, Content = f.Content, SizeBytes = f.SizeBytes })
                    .ToList(),
                Previews = previews
                    .Where(p => p.VariantId == v.Id)
                    .Select(p => new ComponentPreviewDetails
                    {
                        Id = p.Id,
                        Kind = p.Kind,
                        ObjectKey = p.ObjectKey,
                        ContentType = p.ContentType,
                        Url = p.Url,
                        AltText = p.AltText,
                        SortOrder = p.SortOrder,
                    })
                    .ToList(),
            }).ToList(),
        };
    }

    private IQueryable<Component> PubliclyVisible(IQueryable<Component> components)
        => components.Where(c => c.Status == ComponentStatusEnum.Published
                                 && _context.Users.Any(u => u.Id == c.AuthorId
                                                            && u.Status != UserStatusEnum.Deleted
                                                            && u.Status != UserStatusEnum.Suspended));

    private async Task<PaginatedResult<ComponentSummary>> PageAsync(
        IQueryable<Component> query,
        Func<IQueryable<ListRow>, IOrderedQueryable<ListRow>> order,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > MaxPageSize) pageSize = MaxPageSize;

        int totalItems = await query.CountAsync(cancellationToken);

        IQueryable<ListRow> rows =
            from c in query
            join u in _context.Users on c.AuthorId equals u.Id
            select new ListRow
            {
                Id = c.Id,
                Slug = c.Slug,
                Title = c.Title,
                Status = c.Status,
                AuthorUsername = u.Username,
                AuthorAvatarUrl = u.AvatarUrl,
                AuthorStatus = u.Status,
                UpdatedAt = c.UpdatedAt,
                SubmittedAt = c.SubmittedAt,
                PublishedAt = c.PublishedAt,
            };

        List<ListRow> pageRows = await order(rows)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        List<Guid> ids = pageRows.Select(r => r.Id).ToList();
        Dictionary<Guid, List<CatalogRef>> technologies = await TechnologiesAsync(ids, cancellationToken);
        Dictionary<Guid, List<CatalogRef>> tags = await TagsAsync(ids, cancellationToken);
        Dictionary<Guid, string> covers = await CoversAsync(ids, cancellationToken);

        List<ComponentSummary> items = pageRows.Select(r => new ComponentSummary
        {
            Id = r.Id,
            Slug = r.Slug,
            Title = r.Title,
            Status = r.Status,
            AuthorUsername = r.AuthorUsername,
            AuthorAvatarUrl = r.AuthorAvatarUrl,
            AuthorStatus = r.AuthorStatus,
            Technologies = technologies.GetValueOrDefault(r.Id) ?? [],
            Tags = tags.GetValueOrDefault(r.Id) ?? [],
            CoverObjectKey = covers.GetValueOrDefault(r.Id),
            UpdatedAt = r.UpdatedAt,
            SubmittedAt = r.SubmittedAt,
            PublishedAt = r.PublishedAt,
        }).ToList();

        return new PaginatedResult<ComponentSummary>(items, page, pageSize, totalItems);
    }

    private async Task<Dictionary<Guid, List<CatalogRef>>> TechnologiesAsync(List<Guid> componentIds, CancellationToken cancellationToken)
    {
        if (componentIds.Count == 0) return [];

        var rows = await (
                from v in _context.ComponentVariants
                where componentIds.Contains(v.ComponentId)
                join t in _context.Technologies on v.TechnologyId equals t.Id
                orderby v.CreatedAt, v.Id
                select new { v.ComponentId, t.Slug, t.Name })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.ComponentId)
            .ToDictionary(g => g.Key, g => g.Select(r => new CatalogRef { Slug = r.Slug, Name = r.Name }).ToList());
    }

    private async Task<Dictionary<Guid, List<CatalogRef>>> TagsAsync(List<Guid> componentIds, CancellationToken cancellationToken)
    {
        if (componentIds.Count == 0) return [];

        var rows = await (
                from ct in _context.ComponentTags
                where componentIds.Contains(ct.ComponentId)
                join t in _context.Tags on ct.TagId equals t.Id
                orderby t.Name
                select new { ct.ComponentId, t.Slug, t.Name })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.ComponentId)
            .ToDictionary(g => g.Key, g => g.Select(r => new CatalogRef { Slug = r.Slug, Name = r.Name }).ToList());
    }

    /// <summary>The first image (lowest sort order) of the first variant that has one.</summary>
    private async Task<Dictionary<Guid, string>> CoversAsync(List<Guid> componentIds, CancellationToken cancellationToken)
    {
        if (componentIds.Count == 0) return [];

        var rows = await (
                from v in _context.ComponentVariants
                where componentIds.Contains(v.ComponentId)
                join p in _context.ComponentPreviews on v.Id equals p.VariantId
                where p.Kind == PreviewKindEnum.Image
                join s in _context.StorageObjects on p.StorageObjectId equals (Guid?)s.Id
                orderby v.CreatedAt, v.Id, p.SortOrder
                select new { v.ComponentId, s.ObjectKey })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.ComponentId)
            .ToDictionary(g => g.Key, g => g.First().ObjectKey);
    }

    private static string Normalize(string slug) => (slug ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Makes % and _ in the user's text literal for LIKE (escape character: backslash).</summary>
    private static string EscapeLike(string value)
        => value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");

    private sealed class DetailsRow
    {
        public Component Component { get; init; } = null!;
        public User Author { get; init; } = null!;
    }

    private sealed class ListRow
    {
        public Guid Id { get; init; }
        public string Slug { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public ComponentStatusEnum Status { get; init; }
        public string AuthorUsername { get; init; } = string.Empty;
        public string? AuthorAvatarUrl { get; init; }
        public UserStatusEnum AuthorStatus { get; init; }
        public DateTime UpdatedAt { get; init; }
        public DateTime? SubmittedAt { get; init; }
        public DateTime? PublishedAt { get; init; }
    }
}
