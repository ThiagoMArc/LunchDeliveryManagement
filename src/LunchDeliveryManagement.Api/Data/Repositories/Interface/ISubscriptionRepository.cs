using System.Data;
using System.Linq.Expressions;
using LunchDeliveryManagement.Api.Common.Pagination;
using LunchDeliveryManagement.Api.Entities;
using Microsoft.EntityFrameworkCore.Storage;

namespace LunchDeliveryManagement.Api.Data.Repositories.Interface;

public interface ISubscriptionRepository
{
    Task<PagedResult<Subscription>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<Subscription, bool>>? predicate = null,
        CancellationToken cancellationToken = default);

    Task<Subscription?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    void Add(Subscription subscription);
    void Remove(Subscription subscription);
    void AddDeliveryToASubscription(long subscriptionId, DateTime createdAt);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken = default);

    // Locks the subscription row until the current transaction ends. Returns false when it doesn't exist.
    Task<bool> LockByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<int> CountDeliveriesAsync(long subscriptionId, CancellationToken cancellationToken = default);

    // Subscriptions without deliveries are absent from the result.
    Task<Dictionary<long, int>> CountDeliveriesAsync(IReadOnlyCollection<long> subscriptionIds, CancellationToken cancellationToken = default);
}
