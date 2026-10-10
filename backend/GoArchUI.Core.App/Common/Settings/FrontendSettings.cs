using System;

namespace GoArchUI.Core.App.Common.Settings;

/// <summary>Where the web app lives (the <c>Frontend</c> section). Links in e-mails point there.</summary>
public class FrontendSettings
{
    public string BaseUrl { get; set; } = string.Empty;

    public bool IsValid => Uri.TryCreate(BaseUrl, UriKind.Absolute, out Uri uri)
                           && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    /// <summary><paramref name="pathAndQuery"/> must start with '/'.</summary>
    public string Url(string pathAndQuery) => BaseUrl.TrimEnd('/') + pathAndQuery;
}
