using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.Domain.Tests.Tags.Entity;

public class TagTests
{
    private static readonly DateTime Now = new(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_GeneratesSlugFromTheName()
    {
        Tag tag = new("  Botão Glow!  ", Now);

        Assert.Equal(7, tag.Id.Version);
        Assert.Equal("Botão Glow!", tag.Name);
        Assert.Equal("botao-glow", tag.Slug);
        Assert.Equal(Now, tag.CreatedAt);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("!!!")]
    [InlineData("é!")]
    public void Constructor_WithoutUsableSlug_Fails(string name)
    {
        Assert.Throws<ArgumentException>(() => new Tag(name, Now));
    }

    [Fact]
    public void Constructor_WithNameOverMaximum_Fails()
    {
        Assert.Throws<ArgumentException>(() => new Tag(new string('a', Tag.NameMaxLength + 1), Now));
    }

    [Fact]
    public void SetName_ChangesNameAndSlug()
    {
        Tag tag = new("Glow", Now);

        tag.SetName("Card de Perfil");

        Assert.Equal("Card de Perfil", tag.Name);
        Assert.Equal("card-de-perfil", tag.Slug);
    }

    [Theory]
    [InlineData(" Botao ", "botao")]
    [InlineData(null, "")]
    public void NormalizeSlug_TrimsAndLowercases(string? slug, string expected)
    {
        Assert.Equal(expected, Tag.NormalizeSlug(slug));
    }
}
