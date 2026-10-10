namespace GoArchUI.Core.Infra.Settings;

/// <summary>Sender identity and mail server (the <c>Email</c> section).</summary>
public class EmailSettings
{
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "GoArch";
    public SmtpSettings Smtp { get; set; } = new();
}
