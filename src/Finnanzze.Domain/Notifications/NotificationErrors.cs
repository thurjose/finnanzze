using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Notifications;

public static class NotificationErrors
{
    public static readonly DomainError NoChannel = new("notification.no_channel");
    public static readonly DomainError NotFound = new("notification.not_found", DomainErrorKind.NotFound);
}
