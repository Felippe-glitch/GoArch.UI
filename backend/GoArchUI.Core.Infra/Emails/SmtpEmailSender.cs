using MailKit.Net.Smtp;
using MimeKit;

using GoArchUI.Core.App.Common.Email;
using GoArchUI.Core.Infra.Settings;

namespace GoArchUI.Core.Infra.Emails;

/// <summary>
/// Sends through SMTP with MailKit (System.Net.Mail.SmtpClient is not recommended for new code).
/// One connection per message: plenty for the dispatcher's small batches.
/// </summary>
public class SmtpEmailSender(EmailSettings settings) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using MimeMessage mime = new();
        mime.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
        mime.To.Add(new MailboxAddress(message.ToName, message.ToAddress));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder { HtmlBody = message.HtmlBody, TextBody = message.TextBody }.ToMessageBody();

        SmtpSettings smtp = settings.Smtp;
        using SmtpClient client = new() { Timeout = smtp.TimeoutSeconds * 1000 };

        await client.ConnectAsync(smtp.Host, smtp.Port, smtp.Security, cancellationToken);

        if (!string.IsNullOrEmpty(smtp.Username))
            await client.AuthenticateAsync(smtp.Username, smtp.Password, cancellationToken);

        await client.SendAsync(mime, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}
