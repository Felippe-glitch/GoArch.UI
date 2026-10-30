using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Enums;

namespace GoArchUI.Core.Domain.Tests.Components.Entity;

/// <summary>Format of the component's own values. The rules live in ComponentServiceTests.</summary>
public class ComponentTests
{
    private static readonly DateTime Now = ComponentFactory.Now;

    [Fact]
    public void Constructor_CreatesDraft()
    {
        Component component = new(ComponentFactory.AuthorId, "Botao-Glow", "  Botão Glow  ", "   ", "mit", Now);

        Assert.Equal(7, component.Id.Version);
        Assert.Equal(ComponentFactory.AuthorId, component.AuthorId);
        Assert.Equal("botao-glow", component.Slug);
        Assert.Equal("Botão Glow", component.Title);
        Assert.Null(component.Description);
        Assert.Equal("MIT", component.License);
        Assert.Equal(ComponentStatusEnum.Draft, component.Status);
        Assert.True(component.IsEditable);
        Assert.Equal(Now, component.CreatedAt);
        Assert.Equal(Now, component.UpdatedAt);
        Assert.Null(component.SubmittedAt);
        Assert.Null(component.PublishedAt);
        Assert.Null(component.ReviewNote);
        Assert.Empty(component.Variants);
        Assert.Empty(component.Tags);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("botao glow")]
    [InlineData("botao--glow")]
    [InlineData("botão")]
    public void Constructor_RejectsInvalidSlug(string slug)
    {
        Assert.Throws<ArgumentException>(() => ComponentFactory.Create(slug: slug));
    }

    [Fact]
    public void Constructor_RejectsSlugOverMaximumLength()
    {
        Assert.Throws<ArgumentException>(() => ComponentFactory.Create(slug: new string('a', Component.SlugMaxLength + 1)));
    }

    [Fact]
    public void Constructor_RejectsEmptyAuthor()
    {
        Assert.Throws<ArgumentException>(() => ComponentFactory.Create(authorId: Guid.Empty));
    }

    [Theory]
    [InlineData(" Botao-Glow ", "botao-glow")]
    [InlineData(null, "")]
    public void NormalizeSlug_TrimsAndLowercases(string? slug, string expected)
    {
        Assert.Equal(expected, Component.NormalizeSlug(slug));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("   ")]
    [InlineData(null)]
    public void SetTitle_RejectsInvalidTitle(string? title)
    {
        Component component = ComponentFactory.Create();

        Assert.Throws<ArgumentException>(() => component.SetTitle(title));
    }

    [Fact]
    public void SetTitle_RejectsOverMaximumLength()
    {
        Component component = ComponentFactory.Create();

        Assert.Throws<ArgumentException>(() => component.SetTitle(new string('a', Component.TitleMaxLength + 1)));
    }

    [Fact]
    public void SetDescription_TrimsAndTurnsBlankIntoNull()
    {
        Component component = ComponentFactory.Create();

        component.SetDescription("  texto  ");
        Assert.Equal("texto", component.Description);

        component.SetDescription("  ");
        Assert.Null(component.Description);
    }

    [Fact]
    public void SetDescription_RejectsOverMaximumLength()
    {
        Component component = ComponentFactory.Create();

        Assert.Throws<ArgumentException>(() => component.SetDescription(new string('a', Component.DescriptionMaxLength + 1)));
    }

    [Theory]
    [InlineData("apache-2.0", "Apache-2.0")]
    [InlineData(" unlicense ", "Unlicense")]
    public void SetLicense_StoresCanonicalIdentifier(string license, string expected)
    {
        Component component = ComponentFactory.Create();

        component.SetLicense(license);

        Assert.Equal(expected, component.License);
    }

    [Theory]
    [InlineData("GPL-3.0")]
    [InlineData("")]
    [InlineData(null)]
    public void SetLicense_RejectsLicenseOutsideTheList(string? license)
    {
        Component component = ComponentFactory.Create();

        Assert.Throws<ArgumentException>(() => component.SetLicense(license));
    }

    [Theory]
    [InlineData(ComponentStatusEnum.Draft, true)]
    [InlineData(ComponentStatusEnum.PendingReview, false)]
    [InlineData(ComponentStatusEnum.Published, false)]
    [InlineData(ComponentStatusEnum.Rejected, true)]
    public void SetStatus_DrivesIsEditable(ComponentStatusEnum status, bool editable)
    {
        Component component = ComponentFactory.Create();

        component.SetStatus(status);

        Assert.Equal(status, component.Status);
        Assert.Equal(editable, component.IsEditable);
    }

    [Fact]
    public void SetStatus_RejectsUndefinedValue()
    {
        Component component = ComponentFactory.Create();

        Assert.Throws<ArgumentException>(() => component.SetStatus((ComponentStatusEnum)99));
    }

    [Fact]
    public void SetReviewNote_TrimsAndNullClears()
    {
        Component component = ComponentFactory.Create();

        component.SetReviewNote("  Faltou o preview.  ");
        Assert.Equal("Faltou o preview.", component.ReviewNote);

        component.SetReviewNote(null);
        Assert.Null(component.ReviewNote);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ok")]
    public void SetReviewNote_RejectsBlankOrTooShort(string note)
    {
        Component component = ComponentFactory.Create();

        Assert.Throws<ArgumentException>(() => component.SetReviewNote(note));
    }

    [Fact]
    public void SetReviewNote_RejectsOverMaximumLength()
    {
        Component component = ComponentFactory.Create();

        Assert.Throws<ArgumentException>(() => component.SetReviewNote(new string('a', Component.ReviewNoteMaxLength + 1)));
    }

    [Fact]
    public void DateSetters_StoreTheInstant()
    {
        Component component = ComponentFactory.Create();
        DateTime later = Now.AddHours(1);

        component.SetSubmittedAt(later);
        component.SetPublishedAt(later.AddHours(1));
        component.Touch(later.AddHours(2));

        Assert.Equal(later, component.SubmittedAt);
        Assert.Equal(later.AddHours(1), component.PublishedAt);
        Assert.Equal(later.AddHours(2), component.UpdatedAt);
        Assert.Equal(Now, component.CreatedAt);
    }
}
