using GoArchUI.Core.Domain.Tags.Command;
using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.Domain.Tags.Interfaces.Service;

public interface ITagService
{
    /// <summary>Names are unique ignoring case and accents: two names with the same slug conflict.</summary>
    Task<Tag> Create(CreateTagCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>
    /// The tags with these slugs. Throws <c>EntityNotFoundException</c> naming the unknown ones, so a
    /// typo is never silently dropped.
    /// </summary>
    Task<IReadOnlyList<Tag>> ValidateBySlugs(IReadOnlyCollection<string> slugs, CancellationToken cancellationToken);
}
