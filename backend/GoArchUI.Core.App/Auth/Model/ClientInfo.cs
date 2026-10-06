using System.Net;

namespace GoArchUI.Core.App.Auth.Model;

/// <summary>Who is opening a session, recorded on it for auditing and the future "my devices" page.</summary>
public sealed record ClientInfo(IPAddress IpAddress, string UserAgent);
