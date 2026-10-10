namespace GoArchUI.Core.App.Common.Email;

/// <summary>A rendered e-mail, ready to queue and send. Both bodies are sent (multipart/alternative).</summary>
public sealed record EmailMessage(string ToAddress, string ToName, string Subject, string HtmlBody, string TextBody);
