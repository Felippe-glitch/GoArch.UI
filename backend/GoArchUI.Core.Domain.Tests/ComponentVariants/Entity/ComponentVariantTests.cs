using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.Tests.Components;

namespace GoArchUI.Core.Domain.Tests.ComponentVariants.Entity;

/// <summary>Format of a variant's values. Variants are created by ComponentVariantService (internal constructor).</summary>
public class ComponentVariantTests
{
    private readonly CatalogFixture _catalog = new();

    private async Task<ComponentVariant> GivenVariant()
    {
        Component component = _catalog.GivenDraft();
        return await _catalog.GivenVariant(component);
    }

    [Fact]
    public async Task Created_HasItsData()
    {
        Component component = _catalog.GivenDraft();

        ComponentVariant variant = await _catalog.GivenVariant(component, entryPath: @".\src\app.ts");

        Assert.Equal(7, variant.Id.Version);
        Assert.Equal(component.Id, variant.ComponentId);
        Assert.Equal("20", variant.FrameworkVersion);
        Assert.Equal("src/app.ts", variant.EntryPath);
        Assert.Equal(CatalogFixture.Now, variant.CreatedAt);
        Assert.Equal(CatalogFixture.Now, variant.UpdatedAt);
        Assert.False(variant.HasEntryFile);
        Assert.Empty(variant.Files);
        Assert.Empty(variant.Previews);
    }

    [Fact]
    public async Task SetFrameworkVersion_Trims()
    {
        ComponentVariant variant = await GivenVariant();

        variant.SetFrameworkVersion(" 20.1 ");

        Assert.Equal("20.1", variant.FrameworkVersion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task SetFrameworkVersion_RejectsBlank(string? version)
    {
        ComponentVariant variant = await GivenVariant();

        Assert.Throws<ArgumentException>(() => variant.SetFrameworkVersion(version));
    }

    [Fact]
    public async Task SetFrameworkVersion_RejectsOverMaximumLength()
    {
        ComponentVariant variant = await GivenVariant();

        Assert.Throws<ArgumentException>(() => variant.SetFrameworkVersion(new string('1', ComponentVariant.FrameworkVersionMaxLength + 1)));
    }

    [Fact]
    public async Task SetEntryPath_Normalizes()
    {
        ComponentVariant variant = await GivenVariant();

        variant.SetEntryPath(@".\src\main.ts");

        Assert.Equal("src/main.ts", variant.EntryPath);
    }

    [Theory]
    [InlineData("../a.ts")]
    [InlineData("/a.ts")]
    [InlineData("")]
    public async Task SetEntryPath_RejectsInvalidPath(string path)
    {
        ComponentVariant variant = await GivenVariant();

        Assert.Throws<ArgumentException>(() => variant.SetEntryPath(path));
    }

    [Fact]
    public async Task Touch_SetsUpdatedAt()
    {
        ComponentVariant variant = await GivenVariant();

        variant.Touch(CatalogFixture.Now.AddHours(1));

        Assert.Equal(CatalogFixture.Now.AddHours(1), variant.UpdatedAt);
    }
}
