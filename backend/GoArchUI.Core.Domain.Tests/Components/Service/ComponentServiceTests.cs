using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.ComponentFiles.Command;
using GoArchUI.Core.Domain.Components.Command;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.Components.Service;
using GoArchUI.Core.Domain.ComponentTags.Entity;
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

    private static CreateComponentCommand ValidCreation(string slug = "botao-glow") => new()
    {
        AuthorId = CatalogFixture.AuthorId,
        Slug = slug,
        Title = "Botão Glow",
        Description = "Um botão com brilho.",
        License = "mit",
    };

    // ---- Validate --------------------------------------------------------

    [Fact]
    public async Task Validate_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.Validate(Guid.CreateVersion7(), Ct));
    }

    [Fact]
    public async Task ValidateEditable_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.ValidateEditable(component.Id, Ct));
    }

    [Fact]
    public async Task ValidateEditable_WhileRejected_ReturnsTheComponent()
    {
        Component component = await _catalog.GivenRejected();

        Assert.Same(component, await Service.ValidateEditable(component.Id, Ct));
    }

    // ---- Create ----------------------------------------------------------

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
    public async Task Create_WithTakenSlug_ThrowsBusinessRule()
    {
        _catalog.GivenDraft("botao-glow");

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Create(ValidCreation("BOTAO-GLOW"), Now, Ct));
        Assert.Single(_catalog.StoredComponents);
    }

    [Fact]
    public async Task Create_WithInvalidData_ThrowsArgumentAndInsertsNothing()
    {
        CreateComponentCommand command = ValidCreation();
        command.License = "GPL-3.0";

        await Assert.ThrowsAsync<ArgumentException>(() => Service.Create(command, Now, Ct));
        await _catalog.ComponentRepository.DidNotReceive().InsertAsync(Arg.Any<Component>(), Arg.Any<CancellationToken>());
    }

    // ---- Edit ------------------------------------------------------------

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
    }

    [Fact]
    public async Task Edit_WhileRejected_IsAllowed()
    {
        Component component = await _catalog.GivenRejected();

        await Service.Edit(component.Id, new EditComponentCommand { Title = "Outro título", License = "MIT" }, Now, Ct);

        Assert.Equal("Outro título", component.Title);
    }

    [Fact]
    public async Task Edit_WhilePublished_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPublished();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Edit(component.Id, new EditComponentCommand { Title = "Outro título", License = "MIT" }, Now, Ct));
        Assert.Equal("Botão Glow", component.Title);
    }

    // ---- SetTags ---------------------------------------------------------

    [Fact]
    public async Task SetTags_LinksTheTagsBySlug()
    {
        Component component = _catalog.GivenDraft();
        Tag button = _catalog.GivenTag("Botão");
        Tag glow = _catalog.GivenTag("Glow");
        DateTime later = Now.AddMinutes(1);

        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagSlugs = [" BOTAO ", "glow", "glow", ""] }, later, Ct);

        Assert.Equal(new HashSet<Guid> { button.Id, glow.Id }, component.Tags.Select(t => t.TagId).ToHashSet());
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
        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagSlugs = ["kept", "removed"] }, Now, Ct);
        ComponentTag keptLink = component.Tags.Single(t => t.TagId == kept.Id);

        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagSlugs = ["kept", "added"] }, Now, Ct);

        Assert.Equal(new HashSet<Guid> { kept.Id, added.Id }, component.Tags.Select(t => t.TagId).ToHashSet());
        Assert.DoesNotContain(component.Tags, t => t.TagId == removed.Id);
        Assert.Same(keptLink, component.Tags.Single(t => t.TagId == kept.Id));
    }

    [Fact]
    public async Task SetTags_WithEmptyList_ClearsTags()
    {
        Component component = _catalog.GivenDraft();
        _catalog.GivenTag("Glow");
        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagSlugs = ["glow"] }, Now, Ct);

        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagSlugs = [] }, Now, Ct);

        Assert.Empty(component.Tags);
    }

    [Fact]
    public async Task SetTags_AcceptsUpToMaximum()
    {
        Component component = _catalog.GivenDraft();
        List<string> slugs = Enumerable.Range(0, ComponentService.MaxTags).Select(i => _catalog.GivenTag($"Tag {i}").Slug).ToList();

        await Service.SetTags(component.Id, new SetComponentTagsCommand { TagSlugs = slugs }, Now, Ct);

        Assert.Equal(ComponentService.MaxTags, component.Tags.Count);
    }

    [Fact]
    public async Task SetTags_OverMaximum_ThrowsBusinessRule()
    {
        Component component = _catalog.GivenDraft();
        List<string> slugs = Enumerable.Range(0, ComponentService.MaxTags + 1).Select(i => _catalog.GivenTag($"Tag {i}").Slug).ToList();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.SetTags(component.Id, new SetComponentTagsCommand { TagSlugs = slugs }, Now, Ct));
        Assert.Empty(component.Tags);
    }

    [Fact]
    public async Task SetTags_WithUnknownSlug_ThrowsNotFoundNamingIt()
    {
        Component component = _catalog.GivenDraft();
        _catalog.GivenTag("Glow");

        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            Service.SetTags(component.Id, new SetComponentTagsCommand { TagSlugs = ["glow", "typo"] }, Now, Ct));
        Assert.Contains("typo", ex.Message);
        Assert.Empty(component.Tags);
    }

    [Fact]
    public async Task SetTags_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.SetTags(component.Id, new SetComponentTagsCommand { TagSlugs = [] }, Now, Ct));
    }

    // ---- SubmitForReview -------------------------------------------------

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

    // ---- Approve ---------------------------------------------------------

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

    // ---- Reject ----------------------------------------------------------

    [Fact]
    public async Task Reject_StoresNoteAndMakesItEditable()
    {
        Component component = await _catalog.GivenPendingReview();

        await Service.Reject(component.Id, new RejectComponentCommand { Note = "  Faltou o preview.  " }, Now.AddDays(1), Ct);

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

        await Assert.ThrowsAsync<ArgumentException>(() => Service.Reject(component.Id, new RejectComponentCommand { Note = note }, Now, Ct));
        Assert.Equal(ComponentStatusEnum.PendingReview, component.Status);
    }

    [Fact]
    public async Task Reject_WhileDraft_ThrowsBusinessRule()
    {
        Component component = _catalog.GivenDraft();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Reject(component.Id, new RejectComponentCommand { Note = "Motivo qualquer" }, Now, Ct));
    }

    [Fact]
    public async Task Reject_WhilePublished_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPublished();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Reject(component.Id, new RejectComponentCommand { Note = "Motivo qualquer" }, Now, Ct));
        Assert.Equal(ComponentStatusEnum.Published, component.Status);
    }
}
