using GoArchUI.Core.App.Common.Email;

namespace GoArchUI.Core.Infra.Emails.Entity;

/// <summary>
/// An e-mail waiting for delivery (transactional outbox). It is written in the same transaction as
/// the change that caused it, so a rolled-back registration never sends mail and a committed one
/// never loses it; the dispatcher job delivers it afterwards, retrying with backoff.
/// Persistence-only: not a domain concept, so it lives here rather than in the Domain project.
/// </summary>
public class OutboxEmail
{
    public const int AddressMaxLength = 255;
    public const int NameMaxLength = 100;
    public const int SubjectMaxLength = 200;
    public const int LastErrorMaxLength = 1000;

    public Guid Id { get; private set; }
    public string ToAddress { get; private set; } = string.Empty;
    public string? ToName { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    // Bodies may carry single-use links (tokens): cleared as soon as the e-mail is sent or given up on.
    public string? HtmlBody { get; private set; }
    public string? TextBody { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? FailedAt { get; private set; }

    private OutboxEmail() { }

    public static OutboxEmail Create(EmailMessage message, DateTime utcNow) => new()
    {
        Id = Guid.CreateVersion7(),
        ToAddress = message.ToAddress,
        ToName = message.ToName,
        Subject = message.Subject,
        HtmlBody = message.HtmlBody,
        TextBody = message.TextBody,
        CreatedAt = utcNow,
        NextAttemptAt = utcNow,
    };

    public EmailMessage ToMessage()
        => new(ToAddress, ToName ?? string.Empty, Subject, HtmlBody ?? string.Empty, TextBody ?? string.Empty);

    public void MarkSent(DateTime utcNow)
    {
        Attempts++;
        SentAt = utcNow;
        LastError = null;
        ClearBodies();
    }

    /// <summary>Retries with exponential backoff (1, 4, 16, 64 minutes…) until <paramref name="maxAttempts"/>, then gives up.</summary>
    public void MarkFailedAttempt(string error, DateTime utcNow, int maxAttempts)
    {
        Attempts++;
        LastError = error.Length > LastErrorMaxLength ? error[..LastErrorMaxLength] : error;

        if (Attempts >= maxAttempts)
        {
            FailedAt = utcNow;
            ClearBodies();
        }
        else
        {
            NextAttemptAt = utcNow.AddMinutes(Math.Pow(4, Attempts - 1));
        }
    }

    private void ClearBodies()
    {
        HtmlBody = null;
        TextBody = null;
    }
}
