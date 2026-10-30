using GoArchUI.Core.Domain.Components.Entity;

namespace GoArchUI.Core.Domain.Tests.Components;

/// <summary>Builds valid components, so each test only spells out the data it cares about.</summary>
internal static class ComponentFactory
{
    public static readonly DateTime Now = new(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);
    public static readonly Guid AuthorId = Guid.CreateVersion7();

    public static Component Create(
        string slug = "botao-glow",
        string title = "Botão Glow",
        string? description = "Um botão com brilho.",
        string license = "MIT",
        Guid? authorId = null)
        => new(authorId ?? AuthorId, slug, title, description, license, Now);

    /// <summary>ASCII text of exactly <paramref name="bytes"/> UTF-8 bytes.</summary>
    public static string Content(int bytes) => new('a', bytes);
}
