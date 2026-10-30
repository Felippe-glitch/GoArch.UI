using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Enums;

namespace GoArchUI.Core.Domain.Tests.Technologies;

/// <summary>Builds valid technologies, so each test only spells out the data it cares about.</summary>
internal static class TechnologyFactory
{
    public static readonly DateTime Now = new(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);

    public static Technology Create(
        string slug = "angular",
        string name = "Angular",
        bool isActive = true,
        params string[] extensions)
        => new(slug, name, PreviewTypeEnum.SandboxWeb, """{"provider":"stackblitz","template":"angular-cli"}""",
            extensions.Length == 0 ? [".ts", ".html", ".css"] : extensions, isActive, Now);
}
