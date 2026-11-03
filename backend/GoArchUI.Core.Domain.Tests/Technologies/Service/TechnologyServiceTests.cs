using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Technologies.Command;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Enums;
using GoArchUI.Core.Domain.Technologies.Repository;
using GoArchUI.Core.Domain.Technologies.Service;
using NSubstitute;

namespace GoArchUI.Core.Domain.Tests.Technologies.Service;

public class TechnologyServiceTests
{
    private static readonly DateTime Now = TechnologyFactory.Now;

    private readonly ITechnologyRepository _repository = Substitute.For<ITechnologyRepository>();
    private readonly TechnologyService _service;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public TechnologyServiceTests()
    {
        // Nothing exists unless a test says otherwise.
        _repository.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<Technology>(null!));
        _repository.GetBySlugAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<Technology>(null!));

        _service = new TechnologyService(_repository);
    }

    private Technology GivenExisting(Technology? technology = null)
    {
        technology ??= TechnologyFactory.Create();
        _repository.GetAsync(technology.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult(technology));
        _repository.GetBySlugAsync(technology.Slug, Arg.Any<CancellationToken>()).Returns(Task.FromResult(technology));
        return technology;
    }

    private static CreateTechnologyCommand ValidCreation(string slug = "react") => new()
    {
        Slug = slug,
        Name = "React",
        PreviewType = PreviewTypeEnum.SandboxWeb,
        PreviewConfig = """{"provider":"stackblitz","template":"node"}""",
        AllowedExtensions = ["tsx", ".ts"],
        IsActive = false,
    };

    [Fact]
    public async Task Create_InsertsTheTechnology()
    {
        Technology technology = await _service.Create(ValidCreation(" React "), Now, Ct);

        await _repository.Received(1).InsertAsync(technology, Arg.Any<CancellationToken>());
        Assert.Equal("react", technology.Slug);
        Assert.Equal([".tsx", ".ts"], technology.AllowedExtensions);
        Assert.False(technology.IsActive);
        Assert.Equal(Now, technology.CreatedAt);
    }

    [Fact]
    public async Task Create_WithTakenSlug_ThrowsBusinessRule()
    {
        GivenExisting(TechnologyFactory.Create("react", "React"));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Create(ValidCreation("REACT"), Now, Ct));
        await _repository.DidNotReceive().InsertAsync(Arg.Any<Technology>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Edit_AppliesEveryField()
    {
        Technology technology = GivenExisting();

        await _service.Edit(technology.Id, new EditTechnologyCommand
        {
            Name = "Angular 20",
            PreviewType = PreviewTypeEnum.ExternalEmbed,
            PreviewConfig = "  ",
            AllowedExtensions = ["ts"],
            IsActive = false,
        }, Ct);

        Assert.Equal("Angular 20", technology.Name);
        Assert.Equal(PreviewTypeEnum.ExternalEmbed, technology.PreviewType);
        Assert.Null(technology.PreviewConfig);
        Assert.Equal([".ts"], technology.AllowedExtensions);
        Assert.False(technology.IsActive);
        Assert.Equal("angular", technology.Slug);
    }

    [Fact]
    public async Task Edit_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.Edit(Guid.CreateVersion7(), new EditTechnologyCommand(), Ct));
    }

    [Fact]
    public async Task ValidateBySlug_NormalizesTheSlug()
    {
        Technology technology = GivenExisting();

        Assert.Same(technology, await _service.ValidateBySlug(" ANGULAR ", Ct));
    }

    [Fact]
    public async Task ValidateBySlug_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.ValidateBySlug("cobol", Ct));
    }

    [Fact]
    public async Task GetBySlug_Unknown_ReturnsNull()
    {
        Assert.Null(await _service.GetBySlug("cobol", Ct));
    }
}
