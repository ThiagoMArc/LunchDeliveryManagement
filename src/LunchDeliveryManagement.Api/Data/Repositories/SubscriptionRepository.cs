using System.Data;
using System.Linq.Expressions;
using LunchDeliveryManagement.Api.Common.Pagination;
using LunchDeliveryManagement.Api.Data.Repositories.Interface;
using LunchDeliveryManagement.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LunchDeliveryManagement.Api.Data.Repositories;

public class SubscriptionRepository : ISubscriptionRepository
{
    private readonly AppDbContext _context;
    private const int MaxPageSize = 100;

    public SubscriptionRepository(AppDbContext context)
    {
        _context = context;
    }

    public void Add(Subscription subscription) => _context.Subscriptions.Add(subscription);

    public void Remove(Subscription subscription) => _context.Subscriptions.Remove(subscription);

    public void AddDeliveryToASubscription(long subscriptionId, DateTime createdAt)
    {
        var delivery = new Delivery
        {
            SubscriptionId = subscriptionId,
            CreatedAt = createdAt
        };

        _context.Deliveries.Add(delivery);
    }

    public async Task<Subscription?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        await _context.Subscriptions
            .Include(s => s.Deliveries.OrderByDescending(d => d.CreatedAt))
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        _context.Database.BeginTransactionAsync(cancellationToken);

    public Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken = default) =>
        _context.Database.BeginTransactionAsync(isolationLevel, cancellationToken);

    public async Task<bool> LockByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        // Row lock held until the current transaction ends; concurrent lockers of the same id wait.
        var locked = await _context.Database
            .SqlQuery<long>($"""
                SELECT "Id" AS "Value" FROM food_delivery_schema.subscriptions
                WHERE "Id" = {id} FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        return locked.Count > 0;
    }

    public Task<int> CountDeliveriesAsync(long subscriptionId, CancellationToken cancellationToken = default) =>
        _context.Deliveries.CountAsync(d => d.SubscriptionId == subscriptionId, cancellationToken);

    public Task<Dictionary<long, int>> CountDeliveriesAsync(IReadOnlyCollection<long> subscriptionIds, CancellationToken cancellationToken = default) =>
        _context.Deliveries
            .Where(d => subscriptionIds.Contains(d.SubscriptionId))
            .GroupBy(d => d.SubscriptionId)
            .Select(g => new { SubscriptionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SubscriptionId, x => x.Count, cancellationToken);

    public async Task<PagedResult<Subscription>> GetPagedAsync(int pageNumber, int pageSize, Expression<Func<Subscription, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _context.Subscriptions.AsNoTracking();

        if (predicate is not null)
            query = query.Where(predicate);

        var totalCount = await query.CountAsync(cancellationToken);

        if (totalCount == 0)
            return new PagedResult<Subscription>([], pageNumber, pageSize, totalCount);

        // Skip/Take without a deterministic order returns inconsistent pages.
        // Split query avoids repeating subscription columns on every delivery row (cartesian explosion).
        var items = await query
            .Include(s => s.Deliveries.OrderBy(d => d.CreatedAt))
            .AsSplitQuery()
            .OrderByDescending(s => s.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Subscription>(items, pageNumber, pageSize, totalCount);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => await _context.SaveChangesAsync(cancellationToken);
}
