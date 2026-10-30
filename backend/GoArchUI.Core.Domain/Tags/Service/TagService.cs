using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Tags.Command;
using GoArchUI.Core.Domain.Tags.Entity;
using GoArchUI.Core.Domain.Tags.Interfaces.Service;
using GoArchUI.Core.Domain.Tags.Repository;

namespace GoArchUI.Core.Domain.Tags.Service;

public class TagService(ITagRepository tagRepository) : ITagService
{
    public async Task<Tag> Create(CreateTagCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Tag tag = new(command.Name, utcNow);

        // Same slug means the same name up to case and accents ("Botão" and "botao"): one tag only.
        if ((await tagRepository.GetBySlugsAsync([tag.Slug], cancellationToken)).Count > 0)
            throw new BusinessRuleException($"A tag named like '{tag.Name}' already exists.");

        await tagRepository.InsertAsync(tag, cancellationToken);
        return tag;
    }

    public async Task<IReadOnlyList<Tag>> ValidateBySlugs(IReadOnlyCollection<string> slugs, CancellationToken cancellationToken)
    {
        List<string> normalized = (slugs ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(Tag.NormalizeSlug)
            .Distinct()
            .ToList();
        if (normalized.Count == 0)
            return [];

        IReadOnlyList<Tag> tags = await tagRepository.GetBySlugsAsync(normalized, cancellationToken);

        List<string> missing = normalized.Except(tags.Select(t => t.Slug)).ToList();
        if (missing.Count > 0)
            throw new EntityNotFoundException(nameof(Tag), string.Join(", ", missing));

        return tags;
    }
}
