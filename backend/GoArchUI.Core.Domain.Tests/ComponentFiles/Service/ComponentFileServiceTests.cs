using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.ComponentFiles.Command;
using GoArchUI.Core.Domain.ComponentFiles.Entity;
using GoArchUI.Core.Domain.ComponentFiles.Service;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.Tests.Components;

namespace GoArchUI.Core.Domain.Tests.ComponentFiles.Service;

public class ComponentFileServiceTests
{
    private static readonly DateTime Now = CatalogFixture.Now;

    private readonly CatalogFixture _catalog = new();
    private ComponentFileService Service => _catalog.Files;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(Component Component, ComponentVariant Variant)> GivenDraftVariant()
    {
        Component component = _catalog.GivenDraft();
        ComponentVariant variant = await _catalog.GivenVariant(component);
        return (component, variant);
    }

    private Task<ComponentFile> Upsert(Component component, ComponentVariant variant, string path, string content, DateTime? utcNow = null)
        => Service.Upsert(component.Id, variant.Id, new UpsertComponentFileCommand { Path = path, Content = content }, utcNow ?? Now, Ct);

    [Fact]
    public async Task Upsert_AddsFileWithNormalizedPathAndTouches()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        DateTime later = Now.AddMinutes(1);

        ComponentFile file = await Upsert(component, variant, @".\src\a.ts", "x", later);

        Assert.Same(file, Assert.Single(variant.Files));
        Assert.Equal("src/a.ts", file.Path);
        Assert.Equal(variant.Id, file.VariantId);
        Assert.Equal(later, variant.UpdatedAt);
        Assert.Equal(later, component.UpdatedAt);
    }

    [Fact]
    public async Task Upsert_CollapsesRepeatedSlashes()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        ComponentFile file = await Upsert(component, variant, "src//a.ts", "x");

        Assert.Equal("src/a.ts", file.Path);
    }

    [Fact]
    public async Task Upsert_WithExistingPath_ReplacesTheFile()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        ComponentFile file = await Upsert(component, variant, "src/a.ts", "v1");

        ComponentFile replaced = await Upsert(component, variant, "./src/a.ts", "version 2", Now.AddMinutes(1));

        Assert.Same(file, replaced);
        Assert.Same(file, Assert.Single(variant.Files));
        Assert.Equal("version 2", file.Content);
        Assert.Equal(9, file.SizeBytes);
        Assert.Equal(Now.AddMinutes(1), file.UpdatedAt);
    }

    [Theory]
    [InlineData("src/a.TS")]
    [InlineData("index.html")]
    public async Task Upsert_WithAcceptedExtension_IgnoresCase(string path)
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Upsert(component, variant, path, "x");

        Assert.Single(variant.Files);
    }

    [Theory]
    [InlineData("styles.scss")]
    [InlineData("Makefile")]
    [InlineData("app.ts.exe")]
    public async Task Upsert_WithExtensionNotAccepted_ThrowsBusinessRule(string path)
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Upsert(component, variant, path, "x"));
        Assert.Empty(variant.Files);
    }

    [Theory]
    [InlineData("../a.ts")]
    [InlineData("/a.ts")]
    [InlineData("")]
    public async Task Upsert_WithInvalidPath_ThrowsArgument(string path)
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<ArgumentException>(() => Upsert(component, variant, path, "x"));
    }

    [Fact]
    public async Task Upsert_WithNulCharacter_ThrowsArgument()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<ArgumentException>(() => Upsert(component, variant, "src/a.ts", "a\0b"));
        Assert.Empty(variant.Files);
    }

    [Fact]
    public async Task Upsert_AtMaximumFileSize_Succeeds()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        ComponentFile file = await Upsert(component, variant, "src/a.ts", ComponentFactory.Content(ComponentFileService.MaxFileBytes));

        Assert.Equal(ComponentFileService.MaxFileBytes, file.SizeBytes);
    }

    [Fact]
    public async Task Upsert_OverMaximumFileSize_ThrowsBusinessRule()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Upsert(component, variant, "src/a.ts", ComponentFactory.Content(ComponentFileService.MaxFileBytes + 1)));
        Assert.Empty(variant.Files);
    }

    [Fact]
    public async Task Upsert_CountsUtf8BytesForTheSizeLimit()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        // Half as many characters as the limit, but each "é" takes two bytes: one byte over.
        string content = new string('é', ComponentFileService.MaxFileBytes / 2) + "a";

        await Assert.ThrowsAsync<BusinessRuleException>(() => Upsert(component, variant, "src/a.ts", content));
    }

    [Fact]
    public async Task Upsert_OverTotalSize_ThrowsBusinessRule()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        string maxFile = ComponentFactory.Content(ComponentFileService.MaxFileBytes);
        // Five files of 200 KB fit in 1 MB; a sixth does not.
        for (int i = 0; i < 5; i++)
            await Upsert(component, variant, $"src/f{i}.ts", maxFile);

        await Assert.ThrowsAsync<BusinessRuleException>(() => Upsert(component, variant, "src/f5.ts", maxFile));
        Assert.Equal(5, variant.Files.Count);
    }

    [Fact]
    public async Task Upsert_ReplacingAFile_DoesNotCountItTwiceInTheTotal()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        string maxFile = ComponentFactory.Content(ComponentFileService.MaxFileBytes);
        for (int i = 0; i < 5; i++)
            await Upsert(component, variant, $"src/f{i}.ts", maxFile);

        await Upsert(component, variant, "src/f0.ts", ComponentFactory.Content(ComponentFileService.MaxFileBytes - 1) + "b");

        Assert.Equal(5, variant.Files.Count);
        Assert.Equal(5 * ComponentFileService.MaxFileBytes, variant.Files.Sum(f => f.SizeBytes));
    }

    [Fact]
    public async Task Upsert_OverMaximumFileCount_ThrowsBusinessRule()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        for (int i = 0; i < ComponentFileService.MaxFiles; i++)
            await Upsert(component, variant, $"src/f{i}.ts", "x");

        await Assert.ThrowsAsync<BusinessRuleException>(() => Upsert(component, variant, "src/extra.ts", "x"));
        Assert.Equal(ComponentFileService.MaxFiles, variant.Files.Count);
    }

    [Fact]
    public async Task Upsert_AtMaximumFileCount_StillReplacesExistingFiles()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        for (int i = 0; i < ComponentFileService.MaxFiles; i++)
            await Upsert(component, variant, $"src/f{i}.ts", "x");

        await Upsert(component, variant, "src/f0.ts", "y");

        Assert.Equal("y", variant.Files.Single(f => f.Path == "src/f0.ts").Content);
    }

    [Fact]
    public async Task Upsert_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();
        ComponentVariant variant = component.Variants.Single();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Upsert(component, variant, "src/x.ts", "x"));
    }

    [Fact]
    public async Task Upsert_UnknownVariant_ThrowsNotFound()
    {
        Component component = _catalog.GivenDraft();

        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            Service.Upsert(component.Id, Guid.CreateVersion7(), new UpsertComponentFileCommand { Path = "a.ts", Content = "x" }, Now, Ct));
    }

    [Fact]
    public async Task Remove_RemovesItAndTouches()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();
        await Upsert(component, variant, "src/a.ts", "x");

        await Service.Remove(component.Id, variant.Id, "./src/a.ts", Now.AddMinutes(1), Ct);

        Assert.Empty(variant.Files);
        Assert.Equal(Now.AddMinutes(1), component.UpdatedAt);
    }

    [Fact]
    public async Task Remove_Unknown_ThrowsNotFound()
    {
        (Component component, ComponentVariant variant) = await GivenDraftVariant();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.Remove(component.Id, variant.Id, "src/missing.ts", Now, Ct));
    }

    [Fact]
    public async Task Remove_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();
        ComponentVariant variant = component.Variants.Single();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Remove(component.Id, variant.Id, CatalogFixture.EntryPath, Now, Ct));
        Assert.Single(variant.Files);
    }
}
