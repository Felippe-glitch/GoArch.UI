using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.ComponentPreviews.Command;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;
using GoArchUI.Core.Domain.ComponentPreviews.Service;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.Tests.Components;

namespace GoArchUI.Core.Domain.Tests.ComponentPreviews.Service;

public class ComponentPreviewServiceTests
{
    private static readonly DateTime Now = CatalogFixture.Now;
    private static readonly string[] EmbedHosts = ["dartpad.dev", "www.youtube.com"];

    private readonly CatalogFixture _catalog = new();
    private ComponentPreviewService Service => _catalog.Previews;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(Component Component, ComponentVariant Variant)> GivenDraftVariant()
    {
        Component component = _catalog.GivenDraft();
        return (component, await _catalog.GivenVariant(component));
    }

    private Task<ComponentPreview> AddImage(Component component, ComponentVariant variant, StorageObject? storageObject = null, DateTime? utcNow = null)
    {
        storageObject ??= _catalog.GivenStorageObject();
        return Service.AddMedia(component.Id, variant.Id,
            new AddMediaPreviewCommand { Kind = PreviewKindEnum.Image, StorageObjectId = storageObject.Id }, utcNow ?? Now, Ct);
    }

    private Task<ComponentPreview> AddEmbed(Component component, ComponentVariant variant, string url = "https://dartpad.dev/x")
        => Service.AddEmbed(component.Id, variant.Id, new AddEmbedPreviewCommand { Url = url }, EmbedHosts, Now, Ct);

    // ---- AddMedia --------------------------------------------------------

    [Theory]
    [InlineData(PreviewKindEnum.Image, "image/png")]
    [InlineData(PreviewKindEnum.Video, "video/mp4")]
    public async Task AddMedia_WithMatchingReadyFileOfTheAuthor_AddsAndTouches(PreviewKindEnum kind, string contentType)
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        StorageObject storageObject = _catalog.GivenStorageObject(contentType);
        DateTime later = Now.AddMinutes(1);

        ComponentPreview preview = await Service.AddMedia(component.Id, variant.Id,
            new AddMediaPreviewCommand { Kind = kind, StorageObjectId = storageObject.Id, AltText = "alt" }, later, Ct);

        Assert.Same(preview, Assert.Single(variant.Previews));
        Assert.Equal(kind, preview.Kind);
        Assert.Equal(storageObject.Id, preview.StorageObjectId);
        Assert.Equal(later, variant.UpdatedAt);
        Assert.Equal(later, component.UpdatedAt);
    }

    [Fact]
    public async Task AddMedia_WithUnconfirmedUpload_ThrowsBusinessRule()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<BusinessRuleException>(() => AddImage(component, variant, _catalog.GivenStorageObject(ready: false)));
        Assert.Empty(variant.Previews);
    }

    [Fact]
    public async Task AddMedia_WithFileOfAnotherUser_ThrowsBusinessRule()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            AddImage(component, variant, _catalog.GivenStorageObject(uploadedBy: Guid.CreateVersion7())));
    }

    [Theory]
    [InlineData(PreviewKindEnum.Image, "video/mp4")]
    [InlineData(PreviewKindEnum.Video, "image/png")]
    public async Task AddMedia_WithMismatchedContentType_ThrowsBusinessRule(PreviewKindEnum kind, string contentType)
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        StorageObject storageObject = _catalog.GivenStorageObject(contentType);

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.AddMedia(component.Id, variant.Id,
            new AddMediaPreviewCommand { Kind = kind, StorageObjectId = storageObject.Id }, Now, Ct));
    }

    [Fact]
    public async Task AddMedia_WithEmbedKind_ThrowsArgument()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        StorageObject storageObject = _catalog.GivenStorageObject();

        await Assert.ThrowsAsync<ArgumentException>(() => Service.AddMedia(component.Id, variant.Id,
            new AddMediaPreviewCommand { Kind = PreviewKindEnum.Embed, StorageObjectId = storageObject.Id }, Now, Ct));
    }

    [Fact]
    public async Task AddMedia_WithUnknownStorageObject_ThrowsNotFound()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.AddMedia(component.Id, variant.Id,
            new AddMediaPreviewCommand { Kind = PreviewKindEnum.Image, StorageObjectId = Guid.CreateVersion7() }, Now, Ct));
    }

    [Fact]
    public async Task AddMedia_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() => AddImage(component, component.Variants.Single()));
    }

    // ---- AddEmbed --------------------------------------------------------

    [Fact]
    public async Task AddEmbed_FromAllowedHost_Adds()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        ComponentPreview preview = await AddEmbed(component, variant, " https://DartPad.dev/?id=abc ");

        Assert.Equal(PreviewKindEnum.Embed, preview.Kind);
        Assert.Equal("https://dartpad.dev/?id=abc", preview.Url);
    }

    [Fact]
    public async Task AddEmbed_FromOtherHost_ThrowsBusinessRule()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<BusinessRuleException>(() => AddEmbed(component, variant, "https://evil.example/x"));
        Assert.Empty(variant.Previews);
    }

    [Fact]
    public async Task AddEmbed_WithoutAllowedHosts_ThrowsBusinessRule()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.AddEmbed(component.Id, variant.Id,
            new AddEmbedPreviewCommand { Url = "https://dartpad.dev/x" }, [], Now, Ct));
    }

    [Fact]
    public async Task AddEmbed_OverHttp_ThrowsArgument()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<ArgumentException>(() => AddEmbed(component, variant, "http://dartpad.dev/x"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("/embed")]
    [InlineData("ftp://dartpad.dev/x")]
    [InlineData(null)]
    public async Task AddEmbed_WithInvalidUrl_ThrowsArgument(string? url)
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<ArgumentException>(() => Service.AddEmbed(component.Id, variant.Id,
            new AddEmbedPreviewCommand { Url = url }, EmbedHosts, Now, Ct));
    }

    // ---- limits and order ------------------------------------------------

    [Fact]
    public async Task Add_OverMaximum_ThrowsBusinessRule()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        for (int i = 0; i < ComponentPreviewService.MaxPreviews; i++)
            await AddImage(component, variant);

        await Assert.ThrowsAsync<BusinessRuleException>(() => AddEmbed(component, variant));
        Assert.Equal(ComponentPreviewService.MaxPreviews, variant.Previews.Count);
    }

    [Fact]
    public async Task Add_PutsItAfterTheLastOne_EvenAfterARemoval()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        ComponentPreview first = await AddImage(component, variant);
        ComponentPreview second = await AddImage(component, variant);
        await Service.Remove(component.Id, variant.Id, first.Id, Now, Ct);

        ComponentPreview third = await AddEmbed(component, variant);

        Assert.Equal(0, first.SortOrder);
        Assert.Equal(1, second.SortOrder);
        Assert.Equal(2, third.SortOrder);
    }

    // ---- Remove ----------------------------------------------------------

    [Fact]
    public async Task Remove_RemovesItAndTouches()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        ComponentPreview preview = await AddImage(component, variant);

        await Service.Remove(component.Id, variant.Id, preview.Id, Now.AddMinutes(2), Ct);

        Assert.Empty(variant.Previews);
        Assert.Equal(Now.AddMinutes(2), component.UpdatedAt);
    }

    [Fact]
    public async Task Remove_Unknown_ThrowsNotFound()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.Remove(component.Id, variant.Id, Guid.CreateVersion7(), Now, Ct));
    }

    // ---- Reorder ---------------------------------------------------------

    [Fact]
    public async Task Reorder_AppliesTheNewOrder()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        ComponentPreview a = await AddImage(component, variant);
        ComponentPreview b = await AddImage(component, variant);
        ComponentPreview c = await AddEmbed(component, variant);

        await Service.Reorder(component.Id, variant.Id, new ReorderComponentPreviewsCommand { OrderedIds = [c.Id, a.Id, b.Id] }, Now.AddMinutes(1), Ct);

        Assert.Equal(0, c.SortOrder);
        Assert.Equal(1, a.SortOrder);
        Assert.Equal(2, b.SortOrder);
        Assert.Equal(Now.AddMinutes(1), component.UpdatedAt);
    }

    [Fact]
    public async Task Reorder_WithIncompleteList_ThrowsArgument()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        ComponentPreview a = await AddImage(component, variant);
        await AddImage(component, variant);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            Service.Reorder(component.Id, variant.Id, new ReorderComponentPreviewsCommand { OrderedIds = [a.Id] }, Now, Ct));
    }

    [Fact]
    public async Task Reorder_WithRepeatedOrForeignId_ThrowsArgumentAndKeepsTheOrder()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        ComponentPreview a = await AddImage(component, variant);
        ComponentPreview b = await AddImage(component, variant);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            Service.Reorder(component.Id, variant.Id, new ReorderComponentPreviewsCommand { OrderedIds = [a.Id, a.Id] }, Now, Ct));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            Service.Reorder(component.Id, variant.Id, new ReorderComponentPreviewsCommand { OrderedIds = [a.Id, Guid.CreateVersion7()] }, Now, Ct));
        Assert.Equal(0, a.SortOrder);
        Assert.Equal(1, b.SortOrder);
    }

    [Fact]
    public async Task Reorder_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Reorder(component.Id, component.Variants.Single().Id, new ReorderComponentPreviewsCommand(), Now, Ct));
    }
}
