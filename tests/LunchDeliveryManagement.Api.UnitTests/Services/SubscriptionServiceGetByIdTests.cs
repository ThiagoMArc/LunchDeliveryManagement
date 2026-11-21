using System.Data;
using LunchDeliveryManagement.Api.Entities;
using NSubstitute;

namespace LunchDeliveryManagement.Api.UnitTests.Services;

public class SubscriptionServiceGetByIdTests : SubscriptionServiceTestBase
{
    [Fact]
    public async Task Given_NonExistentSubscription_When_GettingById_Then_ReturnsNullWithoutCountingOrCommitting()
    {
        Repository.GetByIdAsync(1, Token).Returns((Subscription?)null);

        var response = await Service.GetByIdAsync(1, Token);

        Assert.Null(response);
        await Repository.DidNotReceive().CountDeliveriesAsync(Arg.Any<long>(), Arg.Any<CancellationToken>());
        await Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_ExistingSubscription_When_GettingById_Then_MapsSubscriptionAndDeliveries()
    {
        var subscription = CreateSubscription(1, deliveries: 2);
        Repository.GetByIdAsync(1, Token).Returns(subscription);
        Repository.CountDeliveriesAsync(1, Token).Returns(2);

        var response = await Service.GetByIdAsync(1, Token);

        Assert.NotNull(response);
        Assert.Equal(subscription.Id, response.Id);
        Assert.Equal(subscription.Name, response.Name);
        Assert.Equal(subscription.Description, response.Description);
        Assert.Equal(subscription.CreatedAt, response.CreatedAt);
        Assert.Equal(
            subscription.Deliveries.Select(d => (d.Id, d.CreatedAt)),
            response.Deliveries.Select(d => (d.Id, d.CreatedAt)));
    }

    [Fact]
    public async Task Given_CountDifferentFromLoadedDeliveries_When_GettingById_Then_DeliveryCountComesFromRepositoryCount()
    {
        // Loaded collection and count deliberately differ: the count must come from the dedicated query.
        Repository.GetByIdAsync(1, Token).Returns(CreateSubscription(1, deliveries: 2));
        Repository.CountDeliveriesAsync(1, Token).Returns(7);

        var response = await Service.GetByIdAsync(1, Token);

        Assert.Equal(7, response!.DeliveryCount);
    }

    [Fact]
    public async Task Given_ExistingSubscription_When_GettingById_Then_ReadsInsideRepeatableReadTransactionAndCommits()
    {
        Repository.GetByIdAsync(1, Token).Returns(CreateSubscription(1));

        await Service.GetByIdAsync(1, Token);

        Received.InOrder(() =>
        {
            Repository.BeginTransactionAsync(IsolationLevel.RepeatableRead, Token);
            Repository.GetByIdAsync(1, Token);
            Repository.CountDeliveriesAsync(1, Token);
            Transaction.CommitAsync(Token);
        });
    }

    [Fact]
    public async Task Given_NonExistentSubscription_When_GettingById_Then_DisposesTransaction()
    {
        Repository.GetByIdAsync(1, Token).Returns((Subscription?)null);

        await Service.GetByIdAsync(1, Token);

        await Transaction.Received(1).DisposeAsync();
    }
}
