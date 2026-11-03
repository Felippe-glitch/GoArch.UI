using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Common.Events;
using GoArchUI.Core.Domain.ComponentFiles.Command;
using GoArchUI.Core.Domain.ComponentPreviews.Command;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;
using GoArchUI.Core.Domain.Components.Command;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.Components.Events;
using GoArchUI.Core.Domain.Components.Service;
using GoArchUI.Core.Domain.ComponentTags.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Command;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.Tags.Entity;
using NSubstitute;

namespace GoArchUI.Core.Domain.Tests.Components.Service;

public class ComponentServiceTests
{
    private static readonly DateTime Now = CatalogFixture.Now;

    private readonly CatalogFixture _catalog = new();
    private ComponentService Service => _catalog.Components;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static CreateComponentCommand ValidCreation(string slug = "botao-glow", Guid? authorId = null) => new()
    {
        AuthorId = authorId ?? CatalogFixture.AuthorId,
        Slug = slug,
        Title = "Botão Glow",
        Description = "Um botão com brilho.",
        License = "mit",
    };

    [Fact]
    public async Task Validate_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.Validate(Guid.CreateVersion7(), Ct));
    }

    [Fact]
    public async Task BeginEdit_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.BeginEdit(component.Id, Ct));
        Assert.Equal(ComponentStatusEnum.PendingReview, component.Status);
    }

    [Fact]
    public async Task BeginEdit_WhileRejected_KeepsTheStatus()
    {
        Component component = await _catalog.GivenRejected();

        Assert.Same(component, await Service.BeginEdit(component.Id, Ct));
        Assert.Equal(ComponentStatusEnum.Rejected, component.Status);
    }

    [Fact]
    public async Task BeginEdit_WhilePublished_MovesToDraftKeepingPublishedAt()
    {
        Component component = await _catalog.GivenPublished();

        Assert.Same(component, await Service.BeginEdit(component.Id, Ct));
        Assert.Equal(ComponentStatusEnum.Draft, component.Status);
        Assert.Equal(Now, component.PublishedAt);
    }

    [Fact]
    public async Task BeginEdit_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.BeginEdit(Guid.CreateVersion7(), Ct));
    }

    public static TheoryData<string> EditKinds =>
    [
        "edit", "tags", "variant-add", "variant-edit", "variant-remove",
        "file-upsert", "file-remove", "preview-add", "preview-remove", "preview-reorder",
    ];

    [Theory]
    [MemberData(nameof(EditKinds))]
    public async Task AnyEdit_OfAPublishedComponent_MovesItToDraftAndKeepsPublishedAt(string kind)
    {
        (Component component, ComponentVariant variant, ComponentPreview preview) = await GivenPublishedWithPreview();
        DateTime later = Now.AddDays(1);

        await ApplyEdit(kind, component, variant, preview, later);

        Assert.Equal(ComponentStatusEnum.Draft, component.Status);
        Assert.Equal(Now, component.PublishedAt);
        Assert.Equal(later, component.UpdatedAt);
    }

    [Fact]
    public async Task Edit_OfAPublishedComponent_ThenResubmitAndReapprove_KeepsTheOriginalPublishedAt()
    {
        Component component = await _catalog.GivenPublished();
        DateTime edited = Now.AddDays(1);
        DateTime resubmitted = Now.AddDays(2);
        DateTime reapproved = Now.AddDays(3);

        await Service.Edit(component.Id, new EditComponentCommand { Title = "Botão Glow 2", License = "MIT" }, edited, Ct);
        await Service.SubmitForReview(component.Id, resubmitted, Ct);
        await Service.Approve(component.Id, CatalogFixture.ModeratorId, reapproved, Ct);

        Assert.Equal(ComponentStatusEnum.Published, component.Status);
        Assert.Equal(Now, component.PublishedAt);
        Assert.Equal(resubmitted, component.SubmittedAt);
        Assert.Equal(reapproved, component.UpdatedAt);
    }

    [Fact]
    public async Task Create_InsertsDraft()
    {
        Component component = await Service.Create(ValidCreation(" Botao-Glow "), Now, Ct);

        await _catalog.ComponentRepository.Received(1).InsertAsync(component, Arg.Any<CancellationToken>());
        Assert.Equal("botao-glow", component.Slug);
        Assert.Equal("MIT", component.License);
        Assert.Equal(CatalogFixture.AuthorId, component.AuthorId);
        Assert.Equal(ComponentStatusEnum.Draft, component.Status);
        Assert.Equal(Now, component.CreatedAt);
    }

    [Fact]
    public async Task Create_ChecksTheSlugAmongTheAuthorsComponents()
    {
        await Service.Create(ValidCreation("botao-glow"), Now, Ct);

        await _catalog.ComponentRepository.Received(1)
            .SlugExistsAsync(CatalogFixture.AuthorId, "botao-glow", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WithSlugTakenBySameAuthor_ThrowsBusinessRule()
    {
        _catalog.GivenDraft("botao-glow");

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Create(ValidCreation("BOTAO-GLOW"), Now, Ct));
        Assert.Single(_catalog.StoredComponents);
    }

    [Fact]
    public async Task Create_WithSlugTakenByAnotherAuthor_IsAccepted()
    {
        Guid otherAuthor = Guid.CreateVersion7();
        _catalog.GivenDraft("botao-glow", authorId: otherAuthor);

        Component component = await Service.Create(ValidCreation("botao-glow"), Now, Ct);

        Assert.Equal(2, _catalog.StoredComponents.Count(c => c.Slug == "botao-glow"));
        Assert.Equal(CatalogFixture.AuthorId, component.AuthorId);
    }

    [Fact]
    public async Task Create_WithInvalidData_ThrowsArgumentAndInsertsNothing()
    {
        CreateComponentCommand command = ValidCreation();
        command.License = "GPL-3.0";

        await Assert.ThrowsAsync<ArgumentException>(() => Service.Create(command, Now, Ct));
        await _catalog.ComponentRepository.DidNotReceive().InsertAsync(Arg.Any<Component>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Edit_ChangesDataAndTouches()
    {
        Component component = _catalog.GivenDraft();
        DateTime later = Now.AddMinutes(5);

        await Service.Edit(component.Id, new EditComponentCommand { Title = "Card de Perfil", Description = "Novo", License = "apache-2.0" }, later, Ct);

        Assert.Equal("Card de Perfil", component.Title);
        Assert.Equal("Novo", component.Description);
        Assert.Equal("Apache-2.0", component.License);
        Assert.Equal(later, component.UpdatedAt);
        Assert.Equal(ComponentStatusEnum.Draft, component.Status);
    }

    [Fact]
    public async Task Edit_WithOnlyTheTitle_KeepsDescriptionAndLicense()
    {
        Component component = _catalog.GivenDraft();
        string? description = component.Description;
        string license = component.License;

        await Service.Edit(component.Id, new EditComponentCommand { Title = "Card de Perfil" }, Now, Ct);

        Assert.Equal("Card de Perfil", component.Title);
        Assert.Equal(description, component.Description);
        Assert.Equal(license, component.License);
    }

    [Fact]
    public async Task Edit_WithEmptyDescription_ClearsIt()
    {
        Component component = _catalog.GivenDraft();
        await Service.Edit(component.Id, new EditComponentCommand { Description = "Algo" }, Now, Ct);

        await Service.Edit(component.Id, new EditComponentCommand { Description = "" }, Now, Ct);

        Assert.Null(component.Description);
    }

    [Fact]
    public async Task Edit_WhileRejected_IsAllowedAndStaysRejected()
    {
        Component component = await _catalog.GivenRejected();

        await Service.Edit(component.Id, new EditComponentCommand { Title = "Outro título", License = "MIT" }, Now, Ct);

        Assert.Equal("Outro título", component.Title);
        Assert.Equal(ComponentStatusEnum.Rejected, component.Status);
    }

    [Fact]
    public async Task Edit_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Edit(component.Id, new EditComponentCommand { Title = "Outro título", License = "MIT" }, Now, Ct));
        Assert.Equal("Botão Glow", component.Title);
    }

    [Fact]
    public async Task SetTags_LinksTheTagsById()
    {
        Component component = _catalog.GivenDraft();
        Tag button = _catalog.GivenTag("Botão");
        Tag glow = _catalog.GivenTag("Glow");
        DateTime later = Now.AddMinutes(1);

        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = [button.Id, glow.Id, glow.Id, Guid.Empty] }, later, Ct);

        Assert.Equal(new HashSet<Guid> { button.Id, glow.Id }, component.Tags.Select(t => t.TagId).ToHashSet());
        Assert.Equal(2, component.Tags.Count);
        Assert.All(component.Tags, t => Assert.Equal(component.Id, t.ComponentId));
        Assert.Equal(later, component.UpdatedAt);
    }

    [Fact]
    public async Task SetTags_RemovesMissingAddsNewAndKeepsExistingLinks()
    {
        Component component = _catalog.GivenDraft();
        Tag kept = _catalog.GivenTag("Kept");
        Tag removed = _catalog.GivenTag("Removed");
        Tag added = _catalog.GivenTag("Added");
        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = [kept.Id, removed.Id] }, Now, Ct);
        ComponentTag keptLink = component.Tags.Single(t => t.TagId == kept.Id);

        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = [kept.Id, added.Id] }, Now, Ct);

        Assert.Equal(new HashSet<Guid> { kept.Id, added.Id }, component.Tags.Select(t => t.TagId).ToHashSet());
        Assert.DoesNotContain(component.Tags, t => t.TagId == removed.Id);
        Assert.Same(keptLink, component.Tags.Single(t => t.TagId == kept.Id));
    }

    [Fact]
    public async Task SetTags_WithEmptyList_ClearsTags()
    {
        Component component = _catalog.GivenDraft();
        Tag glow = _catalog.GivenTag("Glow");
        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = [glow.Id] }, Now, Ct);

        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = [] }, Now, Ct);

        Assert.Empty(component.Tags);
    }

    [Fact]
    public async Task SetTags_AcceptsUpToMaximum()
    {
        Component component = _catalog.GivenDraft();
        List<Guid> ids = Enumerable.Range(0, ComponentService.MaxTags).Select(i => _catalog.GivenTag($"Tag {i}").Id).ToList();

        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = ids }, Now, Ct);

        Assert.Equal(ComponentService.MaxTags, component.Tags.Count);
    }

    [Fact]
    public async Task SetTags_OverMaximum_ThrowsBusinessRule()
    {
        Component component = _catalog.GivenDraft();
        List<Guid> ids = Enumerable.Range(0, ComponentService.MaxTags + 1).Select(i => _catalog.GivenTag($"Tag {i}").Id).ToList();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = ids }, Now, Ct));
        Assert.Empty(component.Tags);
    }

    [Fact]
    public async Task SetTags_WithUnknownId_ThrowsBusinessRuleNamingIt()
    {
        Component component = _catalog.GivenDraft();
        Tag glow = _catalog.GivenTag("Glow");
        Guid unknown = Guid.CreateVersion7();

        BusinessRuleException ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = [glow.Id, unknown] }, Now, Ct));
        Assert.Contains(unknown.ToString(), ex.Message);
        Assert.Empty(component.Tags);
    }

    [Fact]
    public async Task SetTags_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = [] }, Now, Ct));
    }

    [Fact]
    public async Task SubmitForReview_WithoutVariant_ThrowsBusinessRule()
    {
        Component component = _catalog.GivenDraft();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.SubmitForReview(component.Id, Now, Ct));
        Assert.Equal(ComponentStatusEnum.Draft, component.Status);
    }

    [Fact]
    public async Task SubmitForReview_WithoutEntryFile_ThrowsBusinessRuleNamingIt()
    {
        Component component = _catalog.GivenDraft();
        ComponentVariant variant = await _catalog.GivenVariant(component);
        await _catalog.Files.Upsert(component.Id, variant.Id, new UpsertComponentFileCommand { Path = "src/button.component.html", Content = "<button></button>" }, Now, Ct);

        BusinessRuleException ex = await Assert.ThrowsAsync<BusinessRuleException>(() => Service.SubmitForReview(component.Id, Now, Ct));
        Assert.Contains(CatalogFixture.EntryPath, ex.Message);
        Assert.Equal(ComponentStatusEnum.Draft, component.Status);
    }

    [Fact]
    public async Task SubmitForReview_WhenEveryVariantHasItsEntryFile_GoesToPendingReview()
    {
        Component component = await _catalog.GivenSubmittable();
        DateTime later = Now.AddHours(1);

        await Service.SubmitForReview(component.Id, later, Ct);

        Assert.Equal(ComponentStatusEnum.PendingReview, component.Status);
        Assert.Equal(later, component.SubmittedAt);
        Assert.Equal(later, component.UpdatedAt);
        Assert.False(component.IsEditable);
    }

    [Fact]
    public async Task SubmitForReview_AfterRejection_ClearsReviewNote()
    {
        Component component = await _catalog.GivenRejected();

        await Service.SubmitForReview(component.Id, Now.AddDays(1), Ct);

        Assert.Equal(ComponentStatusEnum.PendingReview, component.Status);
        Assert.Null(component.ReviewNote);
        Assert.Equal(Now.AddDays(1), component.SubmittedAt);
    }

    [Fact]
    public async Task SubmitForReview_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.SubmitForReview(component.Id, Now, Ct));
    }

    [Fact]
    public async Task SubmitForReview_WhilePublishedAndUnchanged_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPublished();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.SubmitForReview(component.Id, Now.AddDays(1), Ct));
        Assert.Equal(ComponentStatusEnum.Published, component.Status);
        Assert.Equal(Now, component.SubmittedAt);
    }

    [Fact]
    public async Task SubmitForReview_AfterEditingAPublishedComponent_GoesToPendingReview()
    {
        Component component = await _catalog.GivenPublished();
        await Service.Edit(component.Id, new EditComponentCommand { Title = "Botão Glow 2", License = "MIT" }, Now.AddDays(1), Ct);

        await Service.SubmitForReview(component.Id, Now.AddDays(2), Ct);

        Assert.Equal(ComponentStatusEnum.PendingReview, component.Status);
        Assert.Equal(Now.AddDays(2), component.SubmittedAt);
        Assert.Equal(Now, component.PublishedAt);
    }

    [Fact]
    public async Task Approve_FromPendingReview_Publishes()
    {
        Component component = await _catalog.GivenPendingReview();
        DateTime later = Now.AddDays(1);

        await Service.Approve(component.Id, CatalogFixture.ModeratorId, later, Ct);

        Assert.Equal(ComponentStatusEnum.Published, component.Status);
        Assert.Equal(later, component.PublishedAt);
        Assert.Equal(later, component.UpdatedAt);
    }

    [Fact]
    public async Task Approve_ByTheAuthor_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Approve(component.Id, component.AuthorId, Now, Ct));
        Assert.Equal(ComponentStatusEnum.PendingReview, component.Status);
        Assert.Null(component.PublishedAt);
    }

    [Fact]
    public async Task Approve_WhileDraft_ThrowsBusinessRule()
    {
        Component component = _catalog.GivenDraft();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Approve(component.Id, CatalogFixture.ModeratorId, Now, Ct));
        Assert.Equal(ComponentStatusEnum.Draft, component.Status);
    }

    [Fact]
    public async Task Approve_WhileRejected_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenRejected();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Approve(component.Id, CatalogFixture.ModeratorId, Now, Ct));
    }

    [Fact]
    public async Task Approve_SecondCall_ThrowsAndKeepsPublishedAt()
    {
        Component component = await _catalog.GivenPublished();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Approve(component.Id, CatalogFixture.ModeratorId, Now.AddDays(1), Ct));
        Assert.Equal(Now, component.PublishedAt);
        Assert.Equal(ComponentStatusEnum.Published, component.Status);
    }

    [Fact]
    public async Task Reject_StoresNoteAndMakesItEditable()
    {
        Component component = await _catalog.GivenPendingReview();

        await Service.Reject(component.Id, CatalogFixture.ModeratorId, new RejectComponentCommand { Note = "  Faltou o preview.  " }, Now.AddDays(1), Ct);

        Assert.Equal(ComponentStatusEnum.Rejected, component.Status);
        Assert.Equal("Faltou o preview.", component.ReviewNote);
        Assert.True(component.IsEditable);
        Assert.Null(component.PublishedAt);
        Assert.Equal(Now.AddDays(1), component.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ok")]
    public async Task Reject_WithoutValidNote_ThrowsArgument(string? note)
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<ArgumentException>(() => Service.Reject(component.Id, CatalogFixture.ModeratorId, new RejectComponentCommand { Note = note }, Now, Ct));
        Assert.Equal(ComponentStatusEnum.PendingReview, component.Status);
    }

    [Fact]
    public async Task Reject_ByTheAuthor_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Reject(component.Id, component.AuthorId, new RejectComponentCommand { Note = "Motivo qualquer" }, Now, Ct));
        Assert.Equal(ComponentStatusEnum.PendingReview, component.Status);
        Assert.Null(component.ReviewNote);
    }

    [Fact]
    public async Task Reject_WhileDraft_ThrowsBusinessRule()
    {
        Component component = _catalog.GivenDraft();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Reject(component.Id, CatalogFixture.ModeratorId, new RejectComponentCommand { Note = "Motivo qualquer" }, Now, Ct));
    }

    [Fact]
    public async Task Reject_WhilePublished_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPublished();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Reject(component.Id, CatalogFixture.ModeratorId, new RejectComponentCommand { Note = "Motivo qualquer" }, Now, Ct));
        Assert.Equal(ComponentStatusEnum.Published, component.Status);
    }

    [Fact]
    public async Task Delete_RemovesTheAggregateAndRecordsComponentDeleted()
    {
        Component component = await _catalog.GivenSubmittable();
        DateTime later = Now.AddDays(1);

        await Service.Delete(component.Id, later, Ct);

        await _catalog.ComponentRepository.Received(1).DeleteAsync(component, Arg.Any<CancellationToken>());
        Assert.Empty(_catalog.StoredComponents);
        IDomainEvent recorded = Assert.Single(_catalog.Events);
        ComponentDeleted deleted = Assert.IsType<ComponentDeleted>(recorded);
        Assert.Equal(component.Id, deleted.ComponentId);
        Assert.Equal(component.AuthorId, deleted.AuthorId);
        Assert.Equal(later, deleted.DeletedAt);
        Assert.Equal("ComponentDeleted", recorded.EventType);
        Assert.Equal(component.Id, recorded.AggregateId);
        Assert.Equal(later, recorded.OccurredAt);
    }

    public static TheoryData<string> AnyStatus => ["draft", "pending", "published", "rejected"];

    [Theory]
    [MemberData(nameof(AnyStatus))]
    public async Task Delete_WorksInAnyStatus(string status)
    {
        Component component = status switch
        {
            "draft" => _catalog.GivenDraft(),
            "pending" => await _catalog.GivenPendingReview(),
            "published" => await _catalog.GivenPublished(),
            _ => await _catalog.GivenRejected(),
        };

        await Service.Delete(component.Id, Now, Ct);

        Assert.Empty(_catalog.StoredComponents);
        Assert.Single(_catalog.Events);
    }

    [Fact]
    public async Task Delete_Unknown_ThrowsNotFoundAndRecordsNothing()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.Delete(Guid.CreateVersion7(), Now, Ct));

        await _catalog.ComponentRepository.DidNotReceive().DeleteAsync(Arg.Any<Component>(), Arg.Any<CancellationToken>());
        Assert.Empty(_catalog.Events);
    }

    private async Task<(Component, ComponentVariant, ComponentPreview)> GivenPublishedWithPreview()
    {
        Component component = await _catalog.GivenSubmittable();
        ComponentVariant variant = component.Variants.Single();
        ComponentPreview preview = await _catalog.Previews.AddMedia(component.Id, variant.Id,
            new AddMediaPreviewCommand { Kind = PreviewKindEnum.Image, StorageObjectId = _catalog.GivenStorageObject().Id }, Now, Ct);
        await Service.SubmitForReview(component.Id, Now, Ct);
        await Service.Approve(component.Id, CatalogFixture.ModeratorId, Now, Ct);
        return (component, variant, preview);
    }

    private async Task ApplyEdit(string kind, Component component, ComponentVariant variant, ComponentPreview preview, DateTime utcNow)
    {
        switch (kind)
        {
            case "edit":
                await Service.Edit(component.Id, new EditComponentCommand { Title = "Botão Glow 2", License = "MIT" }, utcNow, Ct);
                break;
            case "tags":
                await Service.SetTags(component.Id, new SetComponentTagsCommand { TagIds = [_catalog.GivenTag("Glow").Id] }, utcNow, Ct);
                break;
            case "variant-add":
                _catalog.GivenTechnology("react", "React", isActive: true, ".tsx");
                await _catalog.Variants.Add(component.Id, new AddComponentVariantCommand { TechnologySlug = "react", FrameworkVersion = "19", EntryPath = "index.tsx" }, utcNow, Ct);
                break;
            case "variant-edit":
                await _catalog.Variants.Edit(component.Id, variant.Id, new EditComponentVariantCommand { FrameworkVersion = "21", EntryPath = CatalogFixture.EntryPath }, utcNow, Ct);
                break;
            case "variant-remove":
                await _catalog.Variants.Remove(component.Id, variant.Id, utcNow, Ct);
                break;
            case "file-upsert":
                await _catalog.Files.Upsert(component.Id, variant.Id, new UpsertComponentFileCommand { Path = "src/extra.ts", Content = "x" }, utcNow, Ct);
                break;
            case "file-remove":
                await _catalog.Files.Remove(component.Id, variant.Id, CatalogFixture.EntryPath, utcNow, Ct);
                break;
            case "preview-add":
                await _catalog.Previews.AddEmbed(component.Id, variant.Id, new AddEmbedPreviewCommand { Url = "https://dartpad.dev/x" }, ["dartpad.dev"], utcNow, Ct);
                break;
            case "preview-remove":
                await _catalog.Previews.Remove(component.Id, variant.Id, preview.Id, utcNow, Ct);
                break;
            case "preview-reorder":
                await _catalog.Previews.Reorder(component.Id, variant.Id, new ReorderComponentPreviewsCommand { OrderedIds = [preview.Id] }, utcNow, Ct);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }
}
