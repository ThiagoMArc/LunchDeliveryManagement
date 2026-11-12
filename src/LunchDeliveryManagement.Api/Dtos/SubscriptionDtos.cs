using System.ComponentModel.DataAnnotations;
using LunchDeliveryManagement.Api.Entities;

namespace LunchDeliveryManagement.Api.Dtos;

// Limits mirror SubscriptionConfiguration so invalid input fails with 400 instead of a database error.
public sealed record CreateSubscriptionRequest(
    [property: Required, StringLength(100, MinimumLength = 1)] string Name,
    [property: Required, StringLength(500, MinimumLength = 1)] string Description);

public sealed record AddDeliveryRequest(DateTimeOffset? CreatedAt);

public sealed record DeliveryResponse(long Id, DateTime CreatedAt);

public sealed record SubscriptionResponse(
    long Id,
    string Name,
    string Description,
    DateTime CreatedAt,
    int DeliveryCount,
    IReadOnlyList<DeliveryResponse> Deliveries);

public static class SubscriptionMappings
{
    // deliveryCount comes from a dedicated query: the loaded Deliveries may not be the full set.
    public static SubscriptionResponse ToResponse(this Subscription subscription, int deliveryCount) =>
        new(
            subscription.Id,
            subscription.Name,
            subscription.Description,
            subscription.CreatedAt,
            deliveryCount,
            subscription.Deliveries.Select(d => d.ToResponse()).ToList());

    public static DeliveryResponse ToResponse(this Delivery delivery) =>
        new(delivery.Id, delivery.CreatedAt);
}
