using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Technologies.Command;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Interfaces.Service;
using GoArchUI.Core.Domain.Technologies.Repository;

namespace GoArchUI.Core.Domain.Technologies.Service;

public class TechnologyService(ITechnologyRepository technologyRepository) : ITechnologyService
{
    public async Task<Technology> Validate(Guid id, CancellationToken cancellationToken)
        => await technologyRepository.GetAsync(id, cancellationToken)
           ?? throw new EntityNotFoundException(nameof(Technology), id.ToString());

    public async Task<Technology> ValidateBySlug(string slug, CancellationToken cancellationToken)
        => await GetBySlug(slug, cancellationToken)
           ?? throw new EntityNotFoundException(nameof(Technology), Technology.NormalizeSlug(slug));

    public async Task<Technology> GetBySlug(string slug, CancellationToken cancellationToken)
        => await technologyRepository.GetBySlugAsync(Technology.NormalizeSlug(slug), cancellationToken);

    public async Task<IReadOnlyList<Technology>> ListActive(CancellationToken cancellationToken)
        => await technologyRepository.ListActiveAsync(cancellationToken);

    public async Task<Technology> Create(CreateTechnologyCommand command, DateTime utcNow, CancellationToken cancellationToken)
    {
        Technology technology = new(command.Slug, command.Name, command.PreviewType, command.PreviewConfig,
            command.AllowedExtensions, command.IsActive, utcNow);

        if (await technologyRepository.GetBySlugAsync(technology.Slug, cancellationToken) is not null)
            throw new BusinessRuleException($"A technology with the slug '{technology.Slug}' already exists.");

        await technologyRepository.InsertAsync(technology, cancellationToken);
        return technology;
    }

    public async Task<Technology> Edit(Guid id, EditTechnologyCommand command, CancellationToken cancellationToken)
    {
        Technology technology = await Validate(id, cancellationToken);

        technology.SetName(command.Name);
        technology.SetPreviewType(command.PreviewType);
        technology.SetPreviewConfig(command.PreviewConfig);
        technology.SetAllowedExtensions(command.AllowedExtensions);
        technology.SetActive(command.IsActive);

        return technology;
    }
}
