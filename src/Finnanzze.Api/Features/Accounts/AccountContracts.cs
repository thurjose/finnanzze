using Finnanzze.Domain.Accounts;

namespace Finnanzze.Api.Features.Accounts;

public sealed record CreateAccountRequest(string Name, AccountType Type, string CurrencyCode, decimal OpeningBalance);

public sealed record UpdateAccountRequest(string Name, decimal OpeningBalance);

public sealed record AccountResponse(
    Guid Id, string Name, AccountType Type, string CurrencyCode, decimal OpeningBalance, decimal Balance);
