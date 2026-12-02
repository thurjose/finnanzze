namespace Finnanzze.Api.Features.Transfers;

public sealed record CreateTransferRequest(Guid OutgoingTransactionId, Guid IncomingTransactionId);

public sealed record TransferResponse(Guid Id, Guid OutgoingTransactionId, Guid IncomingTransactionId);
