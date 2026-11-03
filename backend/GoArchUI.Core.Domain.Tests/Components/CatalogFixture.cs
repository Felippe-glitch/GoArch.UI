using GoArchUI.Core.Domain.Common.Events;
using GoArchUI.Core.Domain.ComponentFiles.Command;
using GoArchUI.Core.Domain.ComponentFiles.Service;
using GoArchUI.Core.Domain.ComponentPreviews.Service;
using GoArchUI.Core.Domain.Components.Command;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Repository;
using GoArchUI.Core.Domain.Components.Service;
using GoArchUI.Core.Domain.ComponentVariants.Command;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Service;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Repository;
using GoArchUI.Core.Domain.StorageObjects.Service;
using GoArchUI.Core.Domain.Tags.Entity;
using GoArchUI.Core.Domain.Tags.Repository;
using GoArchUI.Core.Domain.Tags.Service;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Repository;
using GoArchUI.Core.Domain.Technologies.Service;
using GoArchUI.Core.Domain.Tests.Technologies;
using NSubstitute;

namespace GoArchUI.Core.Domain.Tests.Components;

/// <summary>
/// The real catalog services over repositories faked in memory. Children of a component can only be
/// created through the services (their constructors are internal to the Domain), so tests build
/// their state the way the application does.
/// </summary>
internal sealed class CatalogFixture
{
    public static readonly DateTime Now = ComponentFactory.Now;
    public static readonly Guid AuthorId = ComponentFactory.AuthorId;
    public static readonly Guid ModeratorId = Guid.CreateVersion7();
    public const string EntryPath = "src/button.component.ts";

    public IComponentRepository ComponentRepository { get; } = Substitute.For<IComponentRepository>();
    public ITechnologyRepository TechnologyRepository { get; } = Substitute.For<ITechnologyRepository>();
    public ITagRepository TagRepository { get; } = Substitute.For<ITagRepository>();
    public IStorageObjectRepository StorageObjectRepository { get; } = Substitute.For<IStorageObjectRepository>();
    public IDomainEventOutbox DomainEventOutbox { get; } = Substitute.For<IDomainEventOutbox>();

    public TechnologyService Technologies { get; }
    public TagService Tags { get; }
    public StorageObjectService StorageObjects { get; }
    public ComponentService Components { get; }
    public ComponentVariantService Variants { get; }
    public ComponentFileService Files { get; }
    public ComponentPreviewService Previews { get; }

    public List<Component> StoredComponents { get; } = [];
    public List<Technology> StoredTechnologies { get; } = [];
    public List<Tag> StoredTags { get; } = [];
    public List<StorageObject> StoredObjects { get; } = [];
    /// <summary>Domain events enqueued on <see cref="DomainEventOutbox"/>, in order.</summary>
    public List<IDomainEvent> Events { get; } = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public CatalogFixture()
    {
        ComponentRepository.GetAggregateAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(StoredComponents.SingleOrDefault(c => c.Id == call.ArgAt<Guid>(0))!));
        ComponentRepository.SlugExistsAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(StoredComponents.Any(c => c.AuthorId == call.ArgAt<Guid>(0) && c.Slug == call.ArgAt<string>(1))));
        ComponentRepository.DeleteAsync(Arg.Any<Component>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                StoredComponents.Remove(call.ArgAt<Component>(0));
                return Task.CompletedTask;
            });
        DomainEventOutbox.When(o => o.Enqueue(Arg.Any<IDomainEvent>())).Do(call => Events.Add(call.ArgAt<IDomainEvent>(0)));
        ComponentRepository.InsertAsync(Arg.Any<Component>(), Arg.Any<CancellationToken>())
            .Returns(call => Store(StoredComponents, call.ArgAt<Component>(0)));

        TechnologyRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(StoredTechnologies.SingleOrDefault(t => t.Id == call.ArgAt<Guid>(0))!));
        TechnologyRepository.GetBySlugAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(StoredTechnologies.SingleOrDefault(t => t.Slug == call.ArgAt<string>(0))!));
        TechnologyRepository.InsertAsync(Arg.Any<Technology>(), Arg.Any<CancellationToken>())
            .Returns(call => Store(StoredTechnologies, call.ArgAt<Technology>(0)));

        TagRepository.GetBySlugsAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                List<string> slugs = call.ArgAt<IEnumerable<string>>(0).ToList();
                return Task.FromResult<IReadOnlyList<Tag>>(StoredTags.Where(t => slugs.Contains(t.Slug)).ToList());
            });
        TagRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(StoredTags.SingleOrDefault(t => t.Id == call.ArgAt<Guid>(0))!));
        TagRepository.GetByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                List<Guid> ids = call.ArgAt<IEnumerable<Guid>>(0).ToList();
                return Task.FromResult<IReadOnlyList<Tag>>(StoredTags.Where(t => ids.Contains(t.Id)).ToList());
            });
        // Same comparison as the database: lower(name), ignoring the tag being renamed.
        TagRepository.NameExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(StoredTags.Any(t =>
                string.Equals(t.Name, call.ArgAt<string>(0)?.Trim(), StringComparison.OrdinalIgnoreCase) && t.Id != call.ArgAt<Guid?>(1))));
        TagRepository.InsertAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>())
            .Returns(call => Store(StoredTags, call.ArgAt<Tag>(0)));

        StorageObjectRepository.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(StoredObjects.SingleOrDefault(s => s.Id == call.ArgAt<Guid>(0))!));
        StorageObjectRepository.InsertAsync(Arg.Any<StorageObject>(), Arg.Any<CancellationToken>())
            .Returns(call => Store(StoredObjects, call.ArgAt<StorageObject>(0)));

        Technologies = new TechnologyService(TechnologyRepository);
        Tags = new TagService(TagRepository);
        StorageObjects = new StorageObjectService(StorageObjectRepository);
        Components = new ComponentService(ComponentRepository, Tags, DomainEventOutbox);
        Variants = new ComponentVariantService(Components, Technologies);
        Files = new ComponentFileService(Components, Variants, Technologies);
        Previews = new ComponentPreviewService(Components, Variants, StorageObjects);
    }

    private static Task<T> Store<T>(List<T> list, T item)
    {
        list.Add(item);
        return Task.FromResult(item);
    }

    public Technology GivenTechnology(string slug = "angular", string name = "Angular", bool isActive = true, params string[] extensions)
        => Store(StoredTechnologies, TechnologyFactory.Create(slug, name, isActive, extensions)).Result;

    public Tag GivenTag(string name) => Store(StoredTags, new Tag(name, Now)).Result;

    public StorageObject GivenStorageObject(string contentType = "image/webp", bool ready = true, Guid? uploadedBy = null)
    {
        string extension = "." + contentType[(contentType.IndexOf('/') + 1)..];
        StorageObject storageObject = new("goarch-media", "previews", extension, contentType, 1024, uploadedBy ?? AuthorId, Now);
        StoredObjects.Add(storageObject);
        if (ready)
            StorageObjects.Confirm(storageObject.Id, 1024, null, Now, Ct).GetAwaiter().GetResult();
        return storageObject;
    }

    public Component GivenDraft(string slug = "botao-glow", Guid? authorId = null)
        => Store(StoredComponents, ComponentFactory.Create(slug: slug, authorId: authorId)).Result;

    /// <summary>A variant in <paramref name="technology"/> (Angular by default) of <paramref name="component"/>.</summary>
    public async Task<ComponentVariant> GivenVariant(Component component, Technology? technology = null, string entryPath = EntryPath)
    {
        technology ??= StoredTechnologies.FirstOrDefault(t => t.Slug == "angular") ?? GivenTechnology();
        return await Variants.Add(component.Id, new AddComponentVariantCommand
        {
            TechnologySlug = technology.Slug,
            FrameworkVersion = "20",
            EntryPath = entryPath,
        }, Now, Ct);
    }

    /// <summary>A draft with one variant whose entry file was uploaded: ready to submit.</summary>
    public async Task<Component> GivenSubmittable()
    {
        Component component = GivenDraft();
        ComponentVariant variant = await GivenVariant(component);
        await Files.Upsert(component.Id, variant.Id, new UpsertComponentFileCommand { Path = EntryPath, Content = "export class Button {}" }, Now, Ct);
        return component;
    }

    public async Task<Component> GivenPendingReview()
        => await Components.SubmitForReview((await GivenSubmittable()).Id, Now, Ct);

    public async Task<Component> GivenRejected()
        => await Components.Reject((await GivenPendingReview()).Id, new RejectComponentCommand { Note = "Faltou o preview." }, Now, Ct);

    public async Task<Component> GivenPublished()
        => await Components.Approve((await GivenPendingReview()).Id, ModeratorId, Now, Ct);
}
