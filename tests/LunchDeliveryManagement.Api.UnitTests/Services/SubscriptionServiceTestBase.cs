using System.Data;
using LunchDeliveryManagement.Api.Data.Repositories.Interface;
using LunchDeliveryManagement.Api.Entities;
using LunchDeliveryManagement.Api.Services;
using Microsoft.EntityFrameworkCore.Storage;
using NSubstitute;

namespace LunchDeliveryManagement.Api.UnitTests.Services;

public abstract class SubscriptionServiceTestBase
{
    protected readonly ISubscriptionRepository Repository = Substitute.For<ISubscriptionRepository>();
    protected readonly IDbContextTransaction Transaction = Substitute.For<IDbContextTransaction>();
    protected readonly SubscriptionService Service;
    protected readonly CancellationToken Token = new CancellationTokenSource().Token;

    protected SubscriptionServiceTestBase()
    {
        Repository.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
        Repository.BeginTransactionAsync(Arg.Any<IsolationLevel>(), Arg.Any<CancellationToken>()).Returns(Transaction);

        // Mirrors the real repository (ToDictionaryAsync never returns null); NSubstitute would return null.
        Repository.CountDeliveriesAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>())
            .Returns(_ => new Dictionary<long, int>());

        Service = new SubscriptionService(Repository);
    }

    protected static Subscription CreateSubscription(long id, string name = "Plano Mensal", int deliveries = 0) =>
        new()
        {
            Id = id,
            Name = name,
            Description = $"Description {id}",
            CreatedAt = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc),
            Deliveries = Enumerable.Range(1, deliveries)
                .Select(i => new Delivery
                {
                    Id = id * 100 + i,
                    SubscriptionId = id,
                    CreatedAt = new DateTime(2026, 11, i, 12, 0, 0, DateTimeKind.Utc)
                })
                .ToList()
        };
}
