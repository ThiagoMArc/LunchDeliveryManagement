using System.Data;
using LunchDeliveryManagement.Api.Common.Pagination;
using LunchDeliveryManagement.Api.Data.Repositories.Interface;
using LunchDeliveryManagement.Api.Dtos;
using LunchDeliveryManagement.Api.Entities;
using LunchDeliveryManagement.Api.Services.Interface;

namespace LunchDeliveryManagement.Api.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly ISubscriptionRepository _repository;

    public SubscriptionService(ISubscriptionRepository repository)
    {
        _repository = repository;
    }

    public async Task<SubscriptionResponse> CreateAsync(CreateSubscriptionRequest request, CancellationToken cancellationToken = default)
    {
        var subscription = new Subscription
        {
            Name = request.Name,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow
        };

        _repository.Add(subscription);
        await _repository.SaveChangesAsync(cancellationToken);

        // A subscription that was just created has no deliveries yet.
        return subscription.ToResponse(deliveryCount: 0);
    }

    public async Task<SubscriptionResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        // RepeatableRead: both queries read the same snapshot, so deliveries and deliveryCount always match.
        await using var transaction = await _repository.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);

        var subscription = await _repository.GetByIdAsync(id, cancellationToken);
        if (subscription is null)
            return null;

        var deliveryCount = await _repository.CountDeliveriesAsync(id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return subscription.ToResponse(deliveryCount);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var subscription = await _repository.GetByIdAsync(id, cancellationToken);
        if (subscription is null)
            return false;

        // Deliveries are removed together (cascade delete configured in DeliveryConfiguration).
        _repository.Remove(subscription);
        await _repository.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<PagedResult<SubscriptionResponse>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? name = null,
        CancellationToken cancellationToken = default)
    {
        // ToLower on both sides translates to SQL lower(); Contains escapes % and _ from user input.
        var term = name?.Trim().ToLowerInvariant();

        // RepeatableRead: totalCount, items, deliveries and deliveryCount all come from the same snapshot.
        await using var transaction = await _repository.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);

        var page = string.IsNullOrEmpty(term)
            ? await _repository.GetPagedAsync(pageNumber, pageSize, cancellationToken: cancellationToken)
            : await _repository.GetPagedAsync(pageNumber, pageSize, s => s.Name.ToLower().Contains(term), cancellationToken);

        var deliveryCounts = page.Items.Count == 0
            ? []
            : await _repository.CountDeliveriesAsync(page.Items.Select(s => s.Id).ToList(), cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new PagedResult<SubscriptionResponse>(
            page.Items.Select(s => s.ToResponse(deliveryCounts.GetValueOrDefault(s.Id))).ToList(),
            page.PageNumber,
            page.PageSize,
            page.TotalCount);
    }

    public async Task<AddDeliveryResult> AddDeliveryAsync(long subscriptionId, DateTimeOffset? createdAt = null, CancellationToken cancellationToken = default)
    {
        // Checked before opening the transaction: it needs no database access.
        if (createdAt > DateTimeOffset.UtcNow)
            return AddDeliveryResult.DateInFuture;

        // The row lock serializes concurrent adds for the same subscription, so the count below
        // already includes deliveries committed by a request that held the lock before us.
        await using var transaction = await _repository.BeginTransactionAsync(cancellationToken);

        if (!await _repository.LockByIdAsync(subscriptionId, cancellationToken))
            return AddDeliveryResult.SubscriptionNotFound;

        var deliveries = await _repository.CountDeliveriesAsync(subscriptionId, cancellationToken);
        if (deliveries >= Subscription.MaxDeliveries)
            return AddDeliveryResult.LimitReached;

        // Npgsql only accepts UTC DateTime for "timestamp with time zone"; UtcDateTime normalizes any offset sent.
        var deliveryDate = createdAt?.UtcDateTime ?? DateTime.UtcNow;

        _repository.AddDeliveryToASubscription(subscriptionId, deliveryDate);
        await _repository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return AddDeliveryResult.Added;
    }
}
