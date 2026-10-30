using GoArchUI.Core.Domain.Common;

namespace GoArchUI.Core.Domain.Tests.Common;

public class CatalogTextTests
{
    [Theory]
    [InlineData("src/a.ts", "src/a.ts")]
    [InlineData("./a.ts", "a.ts")]
    [InlineData("././src/a.ts", "src/a.ts")]
    [InlineData(@"a\b.ts", "a/b.ts")]
    [InlineData("  src/a.ts  ", "src/a.ts")]
    [InlineData("a//b.ts", "a/b.ts")]
    [InlineData("a..b.ts", "a..b.ts")]
    [InlineData("src/.eslintrc.json", "src/.eslintrc.json")]
    public void FilePath_ReturnsNormalizedPath(string path, string expected)
    {
        Assert.Equal(expected, CatalogText.FilePath(path));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/a.ts")]
    [InlineData(@"\a.ts")]
    [InlineData("../a.ts")]
    [InlineData("a/../b.ts")]
    [InlineData("src/..")]
    [InlineData("a/./b.ts")]
    [InlineData("src/")]
    [InlineData("./")]
    [InlineData("a\u0000b.ts")]
    [InlineData("a\nb.ts")]
    public void FilePath_RejectsInvalidPath(string? path)
    {
        Assert.Throws<ArgumentException>(() => CatalogText.FilePath(path));
    }

    [Fact]
    public void FilePath_AcceptsMaximumLength()
    {
        string path = new('a', CatalogText.FilePathMaxLength);

        Assert.Equal(path, CatalogText.FilePath(path));
    }

    [Fact]
    public void FilePath_RejectsPathOverMaximumLength()
    {
        Assert.Throws<ArgumentException>(() => CatalogText.FilePath(new string('a', CatalogText.FilePathMaxLength + 1)));
    }

    [Theory]
    [InlineData("Botão Glow!", "botao-glow")]
    [InlineData("  --Card   de   Perfil--  ", "card-de-perfil")]
    [InlineData("a---b", "a-b")]
    [InlineData("Ação & Reação", "acao-reacao")]
    [InlineData("Angular 20", "angular-20")]
    [InlineData("!!!", "")]
    public void Slugify_RemovesAccentsAndCollapsesHyphens(string value, string expected)
    {
        Assert.Equal(expected, CatalogText.Slugify(value));
    }

    [Theory]
    [InlineData("botao-glow", "botao-glow")]
    [InlineData("Botao-Glow", "botao-glow")]
    [InlineData(" card2 ", "card2")]
    public void Slug_ReturnsLowercaseSlug(string value, string expected)
    {
        Assert.Equal(expected, CatalogText.Slug(value, "slug", 3, 100));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("botao glow")]
    [InlineData("botao--glow")]
    [InlineData("-botao")]
    [InlineData("botao-")]
    [InlineData("botão")]
    [InlineData("botao_glow")]
    public void Slug_RejectsInvalidSlug(string value)
    {
        Assert.Throws<ArgumentException>(() => CatalogText.Slug(value, "slug", 3, 100));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Optional_TurnsBlankIntoNull(string? value)
    {
        Assert.Null(CatalogText.Optional(value, "field", 10));
    }

    [Fact]
    public void Optional_RejectsTextOverMaximum()
    {
        Assert.Throws<ArgumentException>(() => CatalogText.Optional(new string('a', 11), "field", 10));
    }

}
