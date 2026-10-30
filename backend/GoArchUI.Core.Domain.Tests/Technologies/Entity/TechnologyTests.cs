using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Enums;

namespace GoArchUI.Core.Domain.Tests.Technologies.Entity;

public class TechnologyTests
{
    private static readonly DateTime Now = TechnologyFactory.Now;

    [Fact]
    public void Constructor_StoresTheData()
    {
        Technology technology = new("Angular", " Angular ", PreviewTypeEnum.SandboxWeb, """ {"provider":"stackblitz"} """, [".ts"], true, Now);

        Assert.Equal(7, technology.Id.Version);
        Assert.Equal("angular", technology.Slug);
        Assert.Equal("Angular", technology.Name);
        Assert.Equal(PreviewTypeEnum.SandboxWeb, technology.PreviewType);
        Assert.Equal("""{"provider":"stackblitz"}""", technology.PreviewConfig);
        Assert.True(technology.IsActive);
        Assert.Equal(Now, technology.CreatedAt);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("Angular CLI")]
    public void Constructor_WithInvalidSlug_Fails(string slug)
    {
        Assert.Throws<ArgumentException>(() => TechnologyFactory.Create(slug: slug));
    }

    [Fact]
    public void SetAllowedExtensions_Normalizes()
    {
        Technology technology = TechnologyFactory.Create();

        technology.SetAllowedExtensions(["ts", ".HTML", " .css ", "ts", ""]);

        Assert.Equal([".ts", ".html", ".css"], technology.AllowedExtensions);
    }

    [Fact]
    public void SetAllowedExtensions_WithoutAny_Fails()
    {
        Technology technology = TechnologyFactory.Create();

        Assert.Throws<ArgumentException>(() => technology.SetAllowedExtensions(["  "]));
        Assert.Throws<ArgumentException>(() => technology.SetAllowedExtensions(null));
    }

    [Fact]
    public void SetPreviewConfig_WithInvalidJson_Fails()
    {
        Technology technology = TechnologyFactory.Create();

        Assert.Throws<ArgumentException>(() => technology.SetPreviewConfig("{not json"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void SetPreviewConfig_WithBlank_StoresNull(string? config)
    {
        Technology technology = TechnologyFactory.Create();

        technology.SetPreviewConfig(config);

        Assert.Null(technology.PreviewConfig);
    }

    [Fact]
    public void SetPreviewType_RejectsUndefinedValue()
    {
        Technology technology = TechnologyFactory.Create();

        Assert.Throws<ArgumentException>(() => technology.SetPreviewType((PreviewTypeEnum)99));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void SetName_RejectsBlank(string name)
    {
        Technology technology = TechnologyFactory.Create();

        Assert.Throws<ArgumentException>(() => technology.SetName(name));
    }

    [Fact]
    public void SetActive_TogglesIt()
    {
        Technology technology = TechnologyFactory.Create();

        technology.SetActive(false);

        Assert.False(technology.IsActive);
    }

    [Theory]
    [InlineData("src/app.ts", ".ts")]
    [InlineData("src/APP.TS", ".ts")]
    [InlineData("Makefile", "")]
    [InlineData(null, "")]
    public void ExtensionOf_ReturnsLowercaseExtensionWithDot(string? path, string expected)
    {
        Assert.Equal(expected, Technology.ExtensionOf(path));
    }
}
