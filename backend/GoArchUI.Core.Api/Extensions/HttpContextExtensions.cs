using GoArchUI.Core.App.Auth.Model;

namespace GoArchUI.Core.Api.Extensions;

public static class HttpContextExtensions
{
    private const int MaxUserAgentLength = 512;

    /// <summary>Who is opening a session, recorded on it.</summary>
    public static ClientInfo GetClientInfo(this HttpContext context)
    {
        string userAgent = context.Request.Headers.UserAgent.ToString();
        if (userAgent.Length > MaxUserAgentLength)
            userAgent = userAgent[..MaxUserAgentLength];

        // RemoteIpAddress is already the real client: UseForwardedHeaders resolved X-Forwarded-For.
        return new ClientInfo(context.Connection.RemoteIpAddress, userAgent.Length > 0 ? userAgent : null);
    }
}
