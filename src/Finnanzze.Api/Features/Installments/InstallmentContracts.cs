namespace Finnanzze.Api.Features.Installments;

public sealed record CreateInstallmentPurchaseRequest(
    Guid AccountId, Guid? CategoryId, decimal Total, int Count, DateOnly Date, string Description);

/// <summary>An installment is charged when its bill closes. The remaining amount is what was not charged yet.</summary>
public sealed record InstallmentPurchaseResponse(
    Guid Id, Guid AccountId, string Description, decimal Total, int Count, int ChargedCount, decimal Remaining);

public enum DeleteScope
{
    /// <summary>It was a mistake: every installment goes, even the ones already charged.</summary>
    All = 1,

    /// <summary>It was canceled or paid off: only the installments that were not charged yet go.</summary>
    Future = 2,
}
