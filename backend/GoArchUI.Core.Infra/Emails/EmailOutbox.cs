using GoArchUI.Core.App.Common.Email;
using GoArchUI.Core.Infra.Emails.Entity;

namespace GoArchUI.Core.Infra.Emails;

/// <summary>
/// Queues e-mails as outbox rows on the request's DbContext. Nothing is written until the use case
/// commits, which makes the e-mail part of the same transaction as the rest of its changes.
/// </summary>
public class EmailOutbox(GoArchUIDbContext context, TimeProvider timeProvider) : IEmailQueue
{
    public void Enqueue(EmailMessage message)
        => context.EmailOutbox.Add(OutboxEmail.Create(message, timeProvider.GetUtcNow().UtcDateTime));
}
