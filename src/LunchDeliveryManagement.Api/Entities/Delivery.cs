namespace LunchDeliveryManagement.Api.Entities;

public class Delivery
{
    public long Id { get; set; }
    public long SubscriptionId { get; set; }
    public Subscription Subscription { get; set; } = default!;

    public DateTime CreatedAt { get; set; }
}
