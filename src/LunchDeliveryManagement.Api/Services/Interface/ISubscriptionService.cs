using LunchDeliveryManagement.Api.Common.Pagination;
using LunchDeliveryManagement.Api.Dtos;

namespace LunchDeliveryManagement.Api.Services.Interface;

public interface ISubscriptionService
{
    Task<SubscriptionResponse> CreateAsync(CreateSubscriptionRequest request, CancellationToken cancellationToken = default);

    Task<SubscriptionResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<PagedResult<SubscriptionResponse>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? name = null,
        CancellationToken cancellationToken = default);

    // Returns false when the subscription does not exist.
    Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default);

    // When createdAt is null the delivery is registered with the current UTC time.
    Task<AddDeliveryResult> AddDeliveryAsync(long subscriptionId, DateTimeOffset? createdAt = null, CancellationToken cancellationToken = default);
}
