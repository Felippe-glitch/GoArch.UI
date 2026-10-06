using System.Threading;
using System.Threading.Tasks;

namespace GoArchUI.Core.App.Common.Email;

/// <summary>Delivers one e-mail right away. Used by the background job, never by request handlers.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
