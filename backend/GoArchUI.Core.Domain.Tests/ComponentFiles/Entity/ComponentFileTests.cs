using GoArchUI.Core.Domain.ComponentFiles.Command;
using GoArchUI.Core.Domain.ComponentFiles.Entity;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.Tests.Components;

namespace GoArchUI.Core.Domain.Tests.ComponentFiles.Entity;

/// <summary>Format of a file's values. Files are created by ComponentFileService (internal constructor).</summary>
public class ComponentFileTests
{
    private readonly CatalogFixture _catalog = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<ComponentFile> GivenFile(string content = "x")
    {
        Component component = _catalog.GivenDraft();
        ComponentVariant variant = await _catalog.GivenVariant(component);
        return await _catalog.Files.Upsert(component.Id, variant.Id, new UpsertComponentFileCommand { Path = "src/a.ts", Content = content }, CatalogFixture.Now, Ct);
    }

    [Fact]
    public async Task Created_StoresContentAndUtf8Size()
    {
        ComponentFile file = await GivenFile("const é = 1;");

        Assert.Equal(7, file.Id.Version);
        Assert.Equal("src/a.ts", file.Path);
        Assert.Equal("const é = 1;", file.Content);
        Assert.Equal(13, file.SizeBytes); // "é" is two bytes in UTF-8
        Assert.Equal(CatalogFixture.Now, file.UpdatedAt);
    }

    [Fact]
    public async Task SetContent_RecomputesSize()
    {
        ComponentFile file = await GivenFile();

        file.SetContent("version 2");

        Assert.Equal("version 2", file.Content);
        Assert.Equal(9, file.SizeBytes);
    }

    [Fact]
    public async Task SetContent_WithNulCharacter_ThrowsArgument()
    {
        ComponentFile file = await GivenFile();

        Assert.Throws<ArgumentException>(() => file.SetContent("a\0b"));
        Assert.Equal("x", file.Content);
    }

    [Fact]
    public async Task SetContent_WithNull_ThrowsArgument()
    {
        ComponentFile file = await GivenFile();

        Assert.Throws<ArgumentException>(() => file.SetContent(null));
    }

    [Fact]
    public void SizeOf_CountsUtf8Bytes()
    {
        Assert.Equal(2, ComponentFile.SizeOf("é"));
        Assert.Equal(0, ComponentFile.SizeOf(null));
    }
}
