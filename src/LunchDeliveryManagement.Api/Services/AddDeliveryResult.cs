namespace LunchDeliveryManagement.Api.Services;

public enum AddDeliveryResult
{
    Added,
    SubscriptionNotFound,
    LimitReached,
    DateInFuture
}
