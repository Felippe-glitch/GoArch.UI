using GoArchUI.Core.Domain.ComponentPreviews.Command;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.Tests.Components;

namespace GoArchUI.Core.Domain.Tests.ComponentPreviews.Entity;

/// <summary>Format of a preview's values. Previews are created by ComponentPreviewService (internal constructors).</summary>
public class ComponentPreviewTests
{
    private static readonly string[] EmbedHosts = ["dartpad.dev"];

    private readonly CatalogFixture _catalog = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(Component Component, ComponentVariant Variant)> GivenDraftVariant()
    {
        Component component = _catalog.GivenDraft();
        return (component, await _catalog.GivenVariant(component));
    }

    private async Task<ComponentPreview> GivenMediaPreview(string? altText = null)
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        StorageObject storageObject = _catalog.GivenStorageObject();
        return await _catalog.Previews.AddMedia(component.Id, variant.Id,
            new AddMediaPreviewCommand { Kind = PreviewKindEnum.Image, StorageObjectId = storageObject.Id, AltText = altText }, CatalogFixture.Now, Ct);
    }

    [Fact]
    public async Task Media_PointsAtTheStoredFile()
    {
        ComponentPreview preview = await GivenMediaPreview("  Botão em hover  ");

        Assert.Equal(7, preview.Id.Version);
        Assert.Equal(PreviewKindEnum.Image, preview.Kind);
        Assert.True(preview.IsMedia);
        Assert.NotNull(preview.StorageObjectId);
        Assert.Null(preview.Url);
        Assert.Equal("Botão em hover", preview.AltText);
        Assert.Equal(0, preview.SortOrder);
        Assert.Equal(CatalogFixture.Now, preview.CreatedAt);
    }

    [Fact]
    public async Task Embed_KeepsTheAbsoluteUrl()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        ComponentPreview preview = await _catalog.Previews.AddEmbed(component.Id, variant.Id,
            new AddEmbedPreviewCommand { Url = "https://dartpad.dev/?id=abc" }, EmbedHosts, CatalogFixture.Now, Ct);

        Assert.Equal(PreviewKindEnum.Embed, preview.Kind);
        Assert.False(preview.IsMedia);
        Assert.Equal("https://dartpad.dev/?id=abc", preview.Url);
        Assert.Null(preview.StorageObjectId);
        Assert.Null(preview.AltText);
    }

    [Theory]
    [InlineData("http://dartpad.dev/x")]
    [InlineData("ftp://dartpad.dev/x")]
    public async Task Embed_WithoutHttps_ThrowsArgument(string url)
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<ArgumentException>(() => _catalog.Previews.AddEmbed(component.Id, variant.Id,
            new AddEmbedPreviewCommand { Url = url }, EmbedHosts, CatalogFixture.Now, Ct));
        Assert.Empty(variant.Previews);
    }

    [Fact]
    public async Task SetAltText_TrimsAndTurnsBlankIntoNull()
    {
        ComponentPreview preview = await GivenMediaPreview("alt");

        preview.SetAltText("  ");

        Assert.Null(preview.AltText);
    }

    [Fact]
    public async Task SetAltText_RejectsOverMaximumLength()
    {
        ComponentPreview preview = await GivenMediaPreview();

        Assert.Throws<ArgumentException>(() => preview.SetAltText(new string('a', ComponentPreview.AltTextMaxLength + 1)));
    }

    [Fact]
    public async Task SetSortOrder_RejectsNegative()
    {
        ComponentPreview preview = await GivenMediaPreview();

        Assert.Throws<ArgumentException>(() => preview.SetSortOrder(-1));
        Assert.Equal(0, preview.SortOrder);
    }
}
