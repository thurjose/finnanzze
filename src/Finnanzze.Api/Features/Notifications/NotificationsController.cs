using Finnanzze.Api.Common;
using Finnanzze.Domain.Notifications;
using Microsoft.AspNetCore.Mvc;

namespace Finnanzze.Api.Features.Notifications;

[Route("api/notifications")]
public sealed class NotificationsController(NotificationService service) : ApiController
{
    /// <summary>The latest notices, newest first.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<NotificationResponse>> List(CancellationToken cancellationToken) =>
        await service.ListAsync(cancellationToken);

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken) =>
        await service.MarkAsReadAsync(id, cancellationToken) is { } error ? Problem(error) : NoContent();

    [HttpPost("read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        await service.MarkAllAsReadAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("settings")]
    public async Task<NotificationSettingsResponse> GetSettings(CancellationToken cancellationToken) =>
        await service.GetSettingsAsync(cancellationToken);

    [HttpPut("settings/{topic}")]
    public async Task<ActionResult<TopicSettingResponse>> UpdateSetting(
        NotificationTopic topic, UpdateTopicSettingRequest request, CancellationToken cancellationToken)
    {
        var result = await service.UpdateSettingAsync(topic, request, cancellationToken);
        return result.IsSuccess ? result.Value : Problem(result.Error);
    }

    /// <summary>Sends a test through every channel available, whatever the settings.</summary>
    [HttpPost("test")]
    public async Task<TestNotificationResponse> Test(CancellationToken cancellationToken) =>
        await service.TestAsync(cancellationToken);
}

[Route("api/push-subscriptions")]
public sealed class PushSubscriptionsController(NotificationService service) : ApiController
{
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Save(SavePushSubscriptionRequest request, CancellationToken cancellationToken)
    {
        await service.SavePushSubscriptionAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        [FromBody] DeletePushSubscriptionRequest request, CancellationToken cancellationToken)
    {
        await service.DeletePushSubscriptionAsync(request, cancellationToken);
        return NoContent();
    }
}
