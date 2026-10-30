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
        _repository.GetBySlugsAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                List<string> slugs = call.ArgAt<IEnumerable<string>>(0).ToList();
                return Task.FromResult<IReadOnlyList<Tag>>(_stored.Where(t => slugs.Contains(t.Slug)).ToList());
            });

        _service = new TagService(_repository);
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
        _stored.Add(new Tag("botao", Now));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.Create(new CreateTagCommand { Name = name }, Now, Ct));
        await _repository.DidNotReceive().InsertAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WithInvalidName_ThrowsArgument()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.Create(new CreateTagCommand { Name = "!!!" }, Now, Ct));
    }

    [Fact]
    public async Task ValidateBySlugs_ReturnsTheTagsNormalizingSlugs()
    {
        Tag glow = new("Glow", Now);
        Tag card = new("Card", Now);
        _stored.AddRange([glow, card]);

        IReadOnlyList<Tag> tags = await _service.ValidateBySlugs([" GLOW ", "card", "card", ""], Ct);

        Assert.Equal(new HashSet<Guid> { glow.Id, card.Id }, tags.Select(t => t.Id).ToHashSet());
    }

    [Fact]
    public async Task ValidateBySlugs_WithUnknownSlugs_ThrowsNotFoundNamingThem()
    {
        _stored.Add(new Tag("Glow", Now));

        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            _service.ValidateBySlugs(["glow", "typo", "other"], Ct));
        Assert.Contains("typo", ex.Message);
        Assert.Contains("other", ex.Message);
        Assert.DoesNotContain("glow", ex.Message);
    }

    [Fact]
    public async Task ValidateBySlugs_WithNothing_ReturnsEmptyWithoutQuerying()
    {
        Assert.Empty(await _service.ValidateBySlugs([], Ct));
        Assert.Empty(await _service.ValidateBySlugs(null!, Ct));
        await _repository.DidNotReceive().GetBySlugsAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>());
    }
}
