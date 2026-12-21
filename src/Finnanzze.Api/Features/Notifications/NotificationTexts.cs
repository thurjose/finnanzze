using System.Globalization;
using Finnanzze.Domain.Notifications;
using Finnanzze.Domain.Preferences;

namespace Finnanzze.Api.Features.Notifications;

/// <summary>
/// Texts of push and email, which leave the app already written. The app writes its own from the same values
/// (web/src/i18n). Money and dates are always in the Brazilian format (D-027).
/// </summary>
public static class NotificationTexts
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public static OutgoingMessage For(Notification notification, LanguagePreference language)
    {
        var english = language == LanguagePreference.English;
        var subject = notification.Subject;
        var amount = notification.Amount?.ToString("C", Brazil) ?? "";
        var date = notification.Date?.ToString("dd/MM", Brazil) ?? "";

        return notification.Type switch
        {
            NotificationType.BillClosing => english
                ? new($"{subject} bill closes on {date}", $"Amount so far: {amount}.", "/cards")
                : new($"A fatura do {subject} fecha em {date}", $"Valor até agora: {amount}.", "/cards"),
            NotificationType.BillDue => english
                ? new($"{subject} bill is due on {date}", $"Amount to pay: {amount}.", "/cards")
                : new($"A fatura do {subject} vence em {date}", $"Falta pagar {amount}.", "/cards"),
            NotificationType.NewDevice => english
                ? new("Sign-in on a new device", $"{Device(subject, english)} signed in to your account. If it was not you, change your password and sign out everywhere in Settings.", "/settings")
                : new("Login num dispositivo novo", $"{Device(subject, english)} entrou na sua conta. Se não foi você, troque a senha e saia de todos os dispositivos em Configurações.", "/settings"),
            NotificationType.SyncFailed => english
                ? new($"{Connection(subject)}: sync failed", "New transactions may be missing. Open the app to see what happened.", "/settings")
                : new($"{Connection(subject)}: a sincronização falhou", "Podem faltar lançamentos novos. Abra o app para ver o que houve.", "/settings"),
            NotificationType.SyncStale => english
                ? new($"{Connection(subject)}: no new data since {date}", "Pluggy refreshes once a day. Open the app to check the connection.", "/settings")
                : new($"{Connection(subject)}: sem dados novos desde {date}", "A Pluggy atualiza uma vez por dia. Abra o app para conferir a conexão.", "/settings"),
            NotificationType.AuthorizationExpiring => english
                ? new($"{Connection(subject)}: authorization ends on {date}", "Renew it in Meu Pluggy so the transactions keep coming.", "/settings")
                : new($"{Connection(subject)}: a autorização vence em {date}", "Renove no Meu Pluggy para os lançamentos continuarem chegando.", "/settings"),
            NotificationType.AuthorizationExpired => english
                ? new($"{Connection(subject)}: authorization ended", "Transactions stopped coming. Open the app to see how to renew it.", "/settings")
                : new($"{Connection(subject)}: a autorização venceu", "Os lançamentos pararam de chegar. Abra o app para ver como renovar.", "/settings"),
            NotificationType.ClientSecretExpiring => english
                ? new($"Pluggy Client Secret valid until {date}", "Create a new one in the Pluggy Passport and change it on the server.", "/settings")
                : new($"Client Secret da Pluggy válido até {date}", "Crie um novo no Pluggy Passport e troque no servidor.", "/settings"),
            _ => throw new ArgumentOutOfRangeException(nameof(notification), notification.Type, null),
        };
    }

    /// <param name="language">The language of the user.</param>
    /// <param name="url">The page that takes the new password, with the token in the address.</param>
    public static OutgoingMessage PasswordReset(LanguagePreference language, string url) =>
        language == LanguagePreference.English
            ? new("Finnanzze password", "Open the link below within 1 hour to choose a new password. "
                + "If you did not ask for it, ignore this email: your password stays the same.", url)
            : new("Senha do Finnanzze", "Abra o link abaixo em até 1 hora para criar uma senha nova. "
                + "Se você não pediu, ignore este e-mail: a senha continua a mesma.", url);

    public static OutgoingMessage Test(LanguagePreference language) => language == LanguagePreference.English
        ? new("Finnanzze test", "Notifications reach this device.", "/settings")
        : new("Teste do Finnanzze", "Os avisos chegam neste dispositivo.", "/settings");

    /// <summary>The name the user gave to the connection. It comes first, so the text needs no article.</summary>
    private static string Connection(string name) => name.Length > 0 ? name : "Meu Pluggy";

    private static string Device(string description, bool english) =>
        description.Length > 0 ? description : english ? "A device" : "Um dispositivo";
}
