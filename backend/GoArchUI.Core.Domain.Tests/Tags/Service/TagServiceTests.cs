using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Tags.Command;
using GoArchUI.Core.Domain.Tags.Entity;
using GoArchUI.Core.Domain.Tags.Repository;
using GoArchUI.Core.Domain.Tags.Service;
using NSubstitute;

namespace GoArchUI.Core.Domain.Tests.Tags.Service;

public class TagServiceTests
{
    private static readonly DateTime Now = new(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);

    private readonly ITagRepository _repository = Substitute.For<ITagRepository>();
    private readonly List<Tag> _stored = [];
    private readonly TagService _service;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public TagServiceTests()
    {
        _repository.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(_stored.SingleOrDefault(t => t.Id == call.ArgAt<Guid>(0))!));
        _repository.GetBySlugsAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                List<string> slugs = call.ArgAt<IEnumerable<string>>(0).ToList();
                return Task.FromResult<IReadOnlyList<Tag>>(_stored.Where(t => slugs.Contains(t.Slug)).ToList());
            });
        _repository.GetByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                List<Guid> ids = call.ArgAt<IEnumerable<Guid>>(0).ToList();
                return Task.FromResult<IReadOnlyList<Tag>>(_stored.Where(t => ids.Contains(t.Id)).ToList());
            });
        // Same comparison as the database: lower(name), ignoring the tag being renamed.
        _repository.NameExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(_stored.Any(t =>
                string.Equals(t.Name, call.ArgAt<string>(0)?.Trim(), StringComparison.OrdinalIgnoreCase) && t.Id != call.ArgAt<Guid?>(1))));

        _service = new TagService(_repository);
    }

    private Tag Given(string name)
    {
        Tag tag = new(name, Now);
        _stored.Add(tag);
        return tag;
    }

    [Fact]
    public async Task Create_InsertsTheTag()
    {
        Tag tag = await _service.Create(new CreateTagCommand { Name = "  Botão Glow  " }, Now, Ct);

        await _repository.Received(1).InsertAsync(tag, Arg.Any<CancellationToken>());
        Assert.Equal("Botão Glow", tag.Name);
        Assert.Equal("botao-glow", tag.Slug);
    }

    [Theory]
    [InlineData("botao")]
    [InlineData("BOTÃO")]
    [InlineData("Botão")]
    public async Task Create_WithNameOfTheSameSlug_ThrowsBusinessRule(string name)
    {
        Given("botao");

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Create(new CreateTagCommand { Name = name }, Now, Ct));
        await _repository.DidNotReceive().InsertAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WhenNameExistsIgnoringCase_ThrowsBusinessRule()
    {
        // Slug lookup misses on purpose: the name check alone must refuse it.
        _repository.NameExistsAsync("GLOW", null, Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Create(new CreateTagCommand { Name = "GLOW" }, Now, Ct));
        await _repository.DidNotReceive().InsertAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ChecksTheNameWithoutExcludingAnyTag()
    {
        await _service.Create(new CreateTagCommand { Name = "Glow" }, Now, Ct);

        await _repository.Received(1).NameExistsAsync("Glow", null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WithInvalidName_ThrowsArgument()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.Create(new CreateTagCommand { Name = "!!!" }, Now, Ct));
    }

    [Fact]
    public async Task Delete_RemovesTheTag()
    {
        Tag tag = Given("Botão");

        await _service.Delete(tag.Id, Ct);

        await _repository.Received(1).DeleteAsync(tag, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.Delete(Guid.CreateVersion7(), Ct));
        await _repository.DidNotReceive().DeleteAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rename_ChangesTheNameAndRegeneratesTheSlug()
    {
        Tag tag = Given("Botao");

        Tag renamed = await _service.Rename(tag.Id, new RenameTagCommand { Name = "  Card de Perfil  " }, Ct);

        Assert.Same(tag, renamed);
        Assert.Equal("Card de Perfil", tag.Name);
        Assert.Equal("card-de-perfil", tag.Slug);
    }

    [Fact]
    public async Task Rename_ToTheSameNameWithOtherCase_IsAllowed()
    {
        Tag tag = Given("botão");

        await _service.Rename(tag.Id, new RenameTagCommand { Name = "Botão" }, Ct);

        Assert.Equal("Botão", tag.Name);
        Assert.Equal("botao", tag.Slug);
        await _repository.Received(1).NameExistsAsync("Botão", tag.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rename_ToAnotherTagsName_ThrowsBusinessRule()
    {
        Given("Glow");
        Tag tag = Given("Card");

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Rename(tag.Id, new RenameTagCommand { Name = "GLOW" }, Ct));
    }

    [Fact]
    public async Task Rename_ToAnotherTagsSlug_ThrowsBusinessRule()
    {
        Given("Botão");
        Tag tag = Given("Card");

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Rename(tag.Id, new RenameTagCommand { Name = "botao!" }, Ct));
    }

    [Fact]
    public async Task Rename_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            _service.Rename(Guid.CreateVersion7(), new RenameTagCommand { Name = "Glow" }, Ct));
    }

    [Fact]
    public async Task Rename_WithInvalidName_ThrowsArgument()
    {
        Tag tag = Given("Glow");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.Rename(tag.Id, new RenameTagCommand { Name = "!!!" }, Ct));
        Assert.Equal("Glow", tag.Name);
    }

    [Fact]
    public async Task Validate_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.Validate(Guid.CreateVersion7(), Ct));
    }

    [Fact]
    public async Task ValidateByIds_ReturnsTheTagsIgnoringRepeatsAndEmptyIds()
    {
        Tag glow = Given("Glow");
        Tag card = Given("Card");

        IReadOnlyList<Tag> tags = await _service.ValidateByIds([glow.Id, card.Id, card.Id, Guid.Empty], Ct);

        Assert.Equal(new HashSet<Guid> { glow.Id, card.Id }, tags.Select(t => t.Id).ToHashSet());
    }

    [Fact]
    public async Task ValidateByIds_WithUnknownIds_ThrowsBusinessRuleNamingThem()
    {
        Tag glow = Given("Glow");
        Guid typo = Guid.CreateVersion7();
        Guid other = Guid.CreateVersion7();

        BusinessRuleException ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ValidateByIds([glow.Id, typo, other], Ct));
        Assert.Contains(typo.ToString(), ex.Message);
        Assert.Contains(other.ToString(), ex.Message);
        Assert.DoesNotContain(glow.Id.ToString(), ex.Message);
    }

    [Fact]
    public async Task ValidateByIds_WithNothing_ReturnsEmptyWithoutQuerying()
    {
        Assert.Empty(await _service.ValidateByIds([], Ct));
        Assert.Empty(await _service.ValidateByIds([Guid.Empty], Ct));
        Assert.Empty(await _service.ValidateByIds(null!, Ct));
        await _repository.DidNotReceive().GetByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>());
    }
}
