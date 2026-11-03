using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Tags.Command;
using GoArchUI.Core.Domain.Tags.Entity;
using GoArchUI.Core.Domain.Tags.Interfaces.Service;
using GoArchUI.Core.Domain.Tags.Repository;

namespace GoArchUI.Core.Domain.Tags.Service;

public class TagService(ITagRepository tagRepository) : ITagService
{
    public async Task<Tag> Validate(Guid id, CancellationToken cancellationToken)
        => await tagRepository.GetAsync(id, cancellationToken)
           ?? throw new EntityNotFoundException(nameof(Tag), id.ToString());

    public async Task<Tag> Create(CreateTagCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Tag tag = new(command.Name, utcNow);

        await EnsureNameIsFree(tag, exceptId: null, cancellationToken);

        await tagRepository.InsertAsync(tag, cancellationToken);
        return tag;
    }

    public async Task<Tag> Rename(Guid id, RenameTagCommand command, CancellationToken cancellationToken)
    {
        Tag tag = await Validate(id, cancellationToken);

        tag.SetName(command.Name);
        await EnsureNameIsFree(tag, exceptId: tag.Id, cancellationToken);

        return tag;
    }

    public async Task Delete(Guid id, CancellationToken cancellationToken)
    {
        Tag tag = await Validate(id, cancellationToken);

        await tagRepository.DeleteAsync(tag, cancellationToken);
    }

    public async Task<IReadOnlyList<Tag>> ValidateByIds(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        List<Guid> distinct = (ids ?? []).Where(id => id != Guid.Empty).Distinct().ToList();
        if (distinct.Count == 0)
            return [];

        IReadOnlyList<Tag> tags = await tagRepository.GetByIdsAsync(distinct, cancellationToken);

        List<Guid> unknown = distinct.Except(tags.Select(t => t.Id)).ToList();
        if (unknown.Count > 0)
            throw new BusinessRuleException($"Unknown tags: {string.Join(", ", unknown)}.");

        return tags;
    }

    /// <summary>Same name ignoring case, or same slug (same name up to accents and punctuation): one tag only.</summary>
    private async Task EnsureNameIsFree(Tag tag, Guid? exceptId, CancellationToken cancellationToken)
    {
        bool slugTaken = (await tagRepository.GetBySlugsAsync([tag.Slug], cancellationToken)).Any(t => t.Id != exceptId);

        if (slugTaken || await tagRepository.NameExistsAsync(tag.Name, exceptId, cancellationToken))
            throw new BusinessRuleException($"A tag named like '{tag.Name}' already exists.");
    }
}
