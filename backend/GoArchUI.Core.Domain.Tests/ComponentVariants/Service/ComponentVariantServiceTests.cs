using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Command;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Service;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Tests.Components;

namespace GoArchUI.Core.Domain.Tests.ComponentVariants.Service;

public class ComponentVariantServiceTests
{
    private static readonly DateTime Now = CatalogFixture.Now;

    private readonly CatalogFixture _catalog = new();
    private ComponentVariantService Service => _catalog.Variants;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static AddComponentVariantCommand Variant(string technologySlug = "angular") => new()
    {
        TechnologySlug = technologySlug,
        FrameworkVersion = " 20.1 ",
        EntryPath = "./src/app.ts",
    };

    [Fact]
    public async Task Add_CreatesVariantForTheTechnology()
    {
        Component component = _catalog.GivenDraft();
        Technology technology = _catalog.GivenTechnology();
        DateTime later = Now.AddMinutes(1);

        ComponentVariant variant = await Service.Add(component.Id, Variant(" ANGULAR "), later, Ct);

        Assert.Same(variant, Assert.Single(component.Variants));
        Assert.Equal(technology.Id, variant.TechnologyId);
        Assert.Equal(component.Id, variant.ComponentId);
        Assert.Equal("20.1", variant.FrameworkVersion);
        Assert.Equal("src/app.ts", variant.EntryPath);
        Assert.Equal(later, component.UpdatedAt);
    }

    [Fact]
    public async Task Add_ForInactiveTechnology_ThrowsBusinessRule()
    {
        Component component = _catalog.GivenDraft();
        _catalog.GivenTechnology("react", "React", isActive: false);

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Add(component.Id, Variant("react"), Now, Ct));
        Assert.Empty(component.Variants);
    }

    [Fact]
    public async Task Add_ForRepeatedTechnology_ThrowsBusinessRule()
    {
        Component component = _catalog.GivenDraft();
        _catalog.GivenTechnology();
        await Service.Add(component.Id, Variant(), Now, Ct);

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Add(component.Id, Variant(), Now, Ct));
        Assert.Single(component.Variants);
    }

    [Fact]
    public async Task Add_ForUnknownTechnology_ThrowsNotFound()
    {
        Component component = _catalog.GivenDraft();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.Add(component.Id, Variant("cobol"), Now, Ct));
    }

    [Fact]
    public async Task Add_WithInvalidEntryPath_ThrowsArgument()
    {
        Component component = _catalog.GivenDraft();
        _catalog.GivenTechnology();
        AddComponentVariantCommand command = Variant();
        command.EntryPath = "../escape.ts";

        await Assert.ThrowsAsync<ArgumentException>(() => Service.Add(component.Id, command, Now, Ct));
        Assert.Empty(component.Variants);
    }

    [Fact]
    public async Task Add_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();
        _catalog.GivenTechnology("react", "React");

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service.Add(component.Id, Variant("react"), Now, Ct));
    }

    [Fact]
    public async Task Edit_ChangesVersionAndNormalizesEntryPath()
    {
        Component component = _catalog.GivenDraft();
        ComponentVariant variant = await _catalog.GivenVariant(component);
        DateTime later = Now.AddMinutes(3);

        await Service.Edit(component.Id, variant.Id, new EditComponentVariantCommand { FrameworkVersion = "21", EntryPath = @".\src\main.ts" }, later, Ct);

        Assert.Equal("21", variant.FrameworkVersion);
        Assert.Equal("src/main.ts", variant.EntryPath);
        Assert.Equal(later, variant.UpdatedAt);
        Assert.Equal(later, component.UpdatedAt);
    }

    [Fact]
    public async Task Edit_WithOnlyTheVersion_KeepsTheEntryPath()
    {
        Component component = _catalog.GivenDraft();
        ComponentVariant variant = await _catalog.GivenVariant(component);

        await Service.Edit(component.Id, variant.Id, new EditComponentVariantCommand { FrameworkVersion = "21" }, Now, Ct);

        Assert.Equal("21", variant.FrameworkVersion);
        Assert.Equal(CatalogFixture.EntryPath, variant.EntryPath);
    }

    [Fact]
    public async Task Edit_UnknownVariant_ThrowsNotFound()
    {
        Component component = _catalog.GivenDraft();

        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            Service.Edit(component.Id, Guid.CreateVersion7(), new EditComponentVariantCommand { FrameworkVersion = "21", EntryPath = "a.ts" }, Now, Ct));
    }

    [Fact]
    public async Task Edit_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();
        Guid variantId = component.Variants.Single().Id;

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Edit(component.Id, variantId, new EditComponentVariantCommand { FrameworkVersion = "21", EntryPath = "a.ts" }, Now, Ct));
    }

    [Fact]
    public async Task Remove_RemovesItAndTouches()
    {
        Component component = _catalog.GivenDraft();
        ComponentVariant variant = await _catalog.GivenVariant(component);

        await Service.Remove(component.Id, variant.Id, Now.AddMinutes(2), Ct);

        Assert.Empty(component.Variants);
        Assert.Equal(Now.AddMinutes(2), component.UpdatedAt);
    }

    [Fact]
    public async Task Remove_UnknownVariant_ThrowsNotFound()
    {
        Component component = _catalog.GivenDraft();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.Remove(component.Id, Guid.CreateVersion7(), Now, Ct));
    }

    [Fact]
    public async Task Remove_WhilePendingReview_ThrowsBusinessRule()
    {
        Component component = await _catalog.GivenPendingReview();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Service.Remove(component.Id, component.Variants.Single().Id, Now, Ct));
        Assert.Single(component.Variants);
    }

    [Fact]
    public void Validate_UnknownVariant_ThrowsNotFound()
    {
        Component component = _catalog.GivenDraft();

        Assert.Throws<EntityNotFoundException>(() => Service.Validate(component, Guid.CreateVersion7()));
    }

    [Fact]
    public async Task AnyChange_ToUnknownComponent_ThrowsNotFound()
    {
        _catalog.GivenTechnology();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service.Add(Guid.CreateVersion7(), Variant(), Now, Ct));
    }
}
