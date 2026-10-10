namespace GoArchUI.Core.App.Common.Email;

/// <summary>
/// Schedules an e-mail instead of sending it. The message is stored with the rest of the use case's
/// changes, so <see cref="IUnitOfWork.CommitAsync"/> persists both or neither, and a background job
/// delivers it afterwards. Requests never wait on (or fail because of) the mail server.
/// </summary>
public interface IEmailQueue
{
    void Enqueue(EmailMessage message);
}
