using System;
using System.Net;
using GoArchUI.Core.App.Common.Email;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Users.Email;

/// <summary>
/// Account e-mails, in Portuguese (the users' default language). Everything that comes from a user
/// or from the configuration is HTML-encoded before going into the HTML body.
/// </summary>
public static class AccountEmails
{
    public static EmailMessage ConfirmEmail(User user, string confirmUrl, TimeSpan validFor)
    {
        string hours = $"{validFor.TotalHours:0} horas";

        return Build(
            user,
            subject: "Confirme seu e-mail no GoArch",
            paragraphs:
            [
                $"Olá, {user.DisplayName}!",
                "Recebemos um cadastro no GoArch com este endereço de e-mail. Para ativar a conta, confirme o endereço pelo link abaixo.",
            ],
            action: ("Confirmar e-mail", confirmUrl),
            footer: $"O link vale por {hours} e só pode ser usado uma vez. Se você não fez esse cadastro, ignore esta mensagem: nenhuma conta será ativada.");
    }

    /// <summary>Sent instead of the confirmation when someone registers with an address that already has an account.</summary>
    public static EmailMessage AccountAlreadyExists(User user, string loginUrl)
        => Build(
            user,
            subject: "Tentativa de cadastro no GoArch",
            paragraphs:
            [
                $"Olá, {user.DisplayName}!",
                "Alguém tentou criar uma conta no GoArch com este endereço de e-mail, mas você já tem uma conta aqui. Nenhuma conta nova foi criada.",
                "Se foi você, basta entrar com sua conta atual.",
            ],
            action: ("Entrar no GoArch", loginUrl),
            footer: "Se não foi você, pode ignorar esta mensagem. Sua conta não foi alterada.");

    /// <summary>Sent when a provider account gets linked to an account that already existed (matched by e-mail).</summary>
    public static EmailMessage ExternalAccountLinked(User user, string provider, string loginUrl)
        => Build(
            user,
            subject: $"Conta {provider} vinculada ao seu GoArch",
            paragraphs:
            [
                $"Olá, {user.DisplayName}!",
                $"Uma conta {provider} com este endereço de e-mail acabou de entrar no GoArch e foi vinculada à sua conta. A partir de agora, ela também dá acesso à sua conta.",
                "Se foi você, não precisa fazer nada.",
            ],
            action: ("Entrar no GoArch", loginUrl),
            footer: $"Se você não reconhece esse acesso, troque sua senha imediatamente (isso encerra as outras sessões) e avise o administrador do GoArch para desvincular a conta {provider}.");

    private static EmailMessage Build(User user, string subject, string[] paragraphs, (string Label, string Url) action, string footer)
    {
        string text = string.Join("\n\n", paragraphs) + $"\n\n{action.Label}: {action.Url}\n\n{footer}\n";

        string html =
            "<div style=\"font-family:Arial,sans-serif;font-size:15px;line-height:1.5;color:#1f2933;max-width:560px\">"
            + string.Concat(Array.ConvertAll(paragraphs, p => $"<p>{WebUtility.HtmlEncode(p)}</p>"))
            + $"<p><a href=\"{WebUtility.HtmlEncode(action.Url)}\" style=\"display:inline-block;padding:10px 18px;background:#2563eb;color:#ffffff;text-decoration:none;border-radius:6px\">{WebUtility.HtmlEncode(action.Label)}</a></p>"
            + $"<p style=\"font-size:13px;color:#52606d\">Se o botão não funcionar, copie este endereço no navegador:<br>{WebUtility.HtmlEncode(action.Url)}</p>"
            + $"<p style=\"font-size:13px;color:#52606d\">{WebUtility.HtmlEncode(footer)}</p>"
            + "</div>";

        return new EmailMessage(user.Email, user.DisplayName, subject, html, text);
    }
}
