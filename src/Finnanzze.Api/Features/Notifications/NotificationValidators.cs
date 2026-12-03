using FluentValidation;

namespace Finnanzze.Api.Features.Notifications;

public sealed class SavePushSubscriptionValidator : AbstractValidator<SavePushSubscriptionRequest>
{
    public const string InvalidEndpoint = "push.invalid_endpoint";
    public const string InvalidKey = "push.invalid_key";

    public SavePushSubscriptionValidator()
    {
        // The server sends requests to this address, so it only accepts the HTTPS of a push service
        RuleFor(request => request.Endpoint)
            .Must(IsHttps).WithErrorCode(InvalidEndpoint);
        RuleFor(request => request.P256dh)
            .NotEmpty().MaximumLength(PushSubscription.KeyMaxLength).WithErrorCode(InvalidKey);
        RuleFor(request => request.Auth)
            .NotEmpty().MaximumLength(PushSubscription.KeyMaxLength).WithErrorCode(InvalidKey);
    }

    public static bool IsHttps(string endpoint) =>
        endpoint.Length <= PushSubscription.EndpointMaxLength
        && Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps;
}

public sealed class DeletePushSubscriptionValidator : AbstractValidator<DeletePushSubscriptionRequest>
{
    public DeletePushSubscriptionValidator() =>
        RuleFor(request => request.Endpoint)
            .Must(SavePushSubscriptionValidator.IsHttps).WithErrorCode(SavePushSubscriptionValidator.InvalidEndpoint);
}
