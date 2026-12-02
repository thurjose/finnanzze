using Finnanzze.Domain.Common;

namespace Finnanzze.Domain.Transactions;

public static class TransferErrors
{
    public static readonly DomainError NotFound = new("transfer.not_found", DomainErrorKind.NotFound);
    public static readonly DomainError AlreadyLinked = new("transfer.already_linked", DomainErrorKind.Conflict);
    public static readonly DomainError DifferentUsers = new("transfer.different_users");
    public static readonly DomainError SameAccount = new("transfer.same_account");
    public static readonly DomainError AmountsDoNotMatch = new("transfer.amounts_do_not_match");
}
