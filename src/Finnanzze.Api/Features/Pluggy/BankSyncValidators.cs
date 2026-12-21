using Finnanzze.Domain.Sync;
using FluentValidation;

namespace Finnanzze.Api.Features.Pluggy;

public sealed class CreateBankConnectionValidator : AbstractValidator<CreateBankConnectionRequest>
{
    private static readonly int[] HistoryChoices = [1, 3, 6, 12];

    public CreateBankConnectionValidator()
    {
        RuleFor(request => request.Name).ConnectionName();
        RuleFor(request => request.ItemId)
            .Must(itemId => BankConnection.IsValidItemId(itemId.Trim()))
            .WithErrorCode(SyncErrors.InvalidItemId.Code);
        RuleFor(request => request.HistoryMonths)
            .Must(months => months is null || HistoryChoices.Contains(months.Value))
            .WithErrorCode(SyncErrors.InvalidHistory.Code);
    }
}

public sealed class ChangeItemValidator : AbstractValidator<ChangeItemRequest>
{
    public ChangeItemValidator() =>
        RuleFor(request => request.ItemId)
            .Must(itemId => BankConnection.IsValidItemId(itemId.Trim()))
            .WithErrorCode(SyncErrors.InvalidItemId.Code);
}

public sealed class UpdateBankConnectionValidator : AbstractValidator<UpdateBankConnectionRequest>
{
    public UpdateBankConnectionValidator() => RuleFor(request => request.Name).ConnectionName();
}

public sealed class ChooseExternalAccountValidator : AbstractValidator<ChooseExternalAccountRequest>
{
    public ChooseExternalAccountValidator()
    {
        RuleFor(request => request.Action).IsInEnum();
        RuleFor(request => request.AccountId)
            .NotNull().When(request => request.Action == ExternalAccountAction.Link)
            .WithErrorCode(SyncErrors.ExternalAccountNotFound.Code);
    }
}

internal static class BankSyncRules
{
    public static void ConnectionName<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Must(name => name.Trim().Length is > 0 and <= BankConnection.NameMaxLength)
            .WithErrorCode(SyncErrors.InvalidName.Code);
}
