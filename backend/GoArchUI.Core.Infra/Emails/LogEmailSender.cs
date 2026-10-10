using Microsoft.Extensions.Logging;

using GoArchUI.Core.App.Common.Email;

namespace GoArchUI.Core.Infra.Emails;

/// <summary>
/// Development stand-in when no SMTP server is configured: writes the e-mail to the log instead.
/// The text body includes single-use links, so the IoC only ever registers this in Development.
/// </summary>
public class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[DEV] No SMTP server configured (Email:Smtp:Host); e-mail logged instead of sent.\nTo: {ToAddress}\nSubject: {Subject}\n\n{TextBody}",
            message.ToAddress, message.Subject, message.TextBody);

        return Task.CompletedTask;
    }
}
