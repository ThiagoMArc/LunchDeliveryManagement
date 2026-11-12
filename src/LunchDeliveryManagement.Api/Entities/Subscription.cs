namespace LunchDeliveryManagement.Api.Entities;

public class Subscription
{
    public const int MaxDeliveries = 20;

    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public ICollection<Delivery> Deliveries { get; set; } = [];
}
