using MailKit.Security;

namespace GoArchUI.Core.Infra.Settings;

/// <summary>Mail server the e-mails are relayed through (the <c>Email:Smtp</c> section).</summary>
public class SmtpSettings
{
    /// <summary>Empty means "no server": accepted only in Development, where e-mails go to the log.</summary>
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// StartTls by default, so neither the credentials nor the messages travel in clear text.
    /// <c>None</c> only makes sense for a local catcher such as Mailpit.
    /// </summary>
    public SecureSocketOptions Security { get; set; } = SecureSocketOptions.StartTls;

    public int TimeoutSeconds { get; set; } = 30;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}
