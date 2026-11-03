namespace GoArchUI.Core.App.ComponentPreviews.Settings;

/// <summary>External embed previews (the <c>Catalog:Embed</c> section).</summary>
public class EmbedSettings
{
    /// <summary>Hosts an embed preview may point at, e.g. "snack.expo.dev", "dartpad.dev". Empty refuses every embed.</summary>
    public string[] AllowedHosts { get; set; } = [];
}
