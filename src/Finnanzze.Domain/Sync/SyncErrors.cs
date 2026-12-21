using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Sync;

public static class SyncErrors
{
    public static readonly DomainError ConnectionNotFound = new("sync.connection_not_found", DomainErrorKind.NotFound);
    public static readonly DomainError ExternalAccountNotFound = new("sync.external_account_not_found", DomainErrorKind.NotFound);
    public static readonly DomainError DuplicateItem = new("sync.duplicate_item", DomainErrorKind.Conflict);
    public static readonly DomainError NotConfigured = new("sync.not_configured", DomainErrorKind.Conflict);
    public static readonly DomainError AccountAlreadyLinked = new("sync.account_already_linked", DomainErrorKind.Conflict);
    public static readonly DomainError InvalidName = new("sync.invalid_name");
    public static readonly DomainError InvalidItemId = new("sync.invalid_item_id");
    public static readonly DomainError InvalidConsentExpiry = new("sync.invalid_consent_expiry");
    public static readonly DomainError InvalidHistory = new("sync.invalid_history");
    public static readonly DomainError ImportFailed = new("sync.import_failed", DomainErrorKind.Conflict);
    public static readonly DomainError CurrencyDoesNotMatch = new("sync.currency_does_not_match");
}
