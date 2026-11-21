using LunchDeliveryManagement.Api.Entities;
using LunchDeliveryManagement.Api.Services;
using NSubstitute;

namespace LunchDeliveryManagement.Api.UnitTests.Services;

public class SubscriptionServiceAddDeliveryTests : SubscriptionServiceTestBase
{
    private const long SubscriptionId = 1;

    private void SetupExistingSubscription(int currentDeliveries)
    {
        Repository.LockByIdAsync(SubscriptionId, Token).Returns(true);
        Repository.CountDeliveriesAsync(SubscriptionId, Token).Returns(currentDeliveries);
    }

    [Fact]
    public async Task Given_FutureDate_When_AddingDelivery_Then_ReturnsDateInFutureWithoutTouchingDatabase()
    {
        var result = await Service.AddDeliveryAsync(SubscriptionId, DateTimeOffset.UtcNow.AddMinutes(5), Token);

        Assert.Equal(AddDeliveryResult.DateInFuture, result);
        Assert.Empty(Repository.ReceivedCalls());
    }

    [Fact]
    public async Task Given_NonExistentSubscription_When_AddingDelivery_Then_ReturnsNotFoundWithoutAddingOrCommitting()
    {
        Repository.LockByIdAsync(SubscriptionId, Token).Returns(false);

        var result = await Service.AddDeliveryAsync(SubscriptionId, null, Token);

        Assert.Equal(AddDeliveryResult.SubscriptionNotFound, result);
        await Repository.DidNotReceive().CountDeliveriesAsync(Arg.Any<long>(), Arg.Any<CancellationToken>());
        Repository.DidNotReceiveWithAnyArgs().AddDeliveryToASubscription(default, default);
        await Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await Transaction.Received(1).DisposeAsync();
    }

    [Theory]
    [InlineData(Subscription.MaxDeliveries)]
    [InlineData(Subscription.MaxDeliveries + 5)]
    public async Task Given_DeliveryLimitReached_When_AddingDelivery_Then_ReturnsLimitReachedWithoutAddingOrCommitting(int currentDeliveries)
    {
        SetupExistingSubscription(currentDeliveries);

        var result = await Service.AddDeliveryAsync(SubscriptionId, null, Token);

        Assert.Equal(AddDeliveryResult.LimitReached, result);
        Repository.DidNotReceiveWithAnyArgs().AddDeliveryToASubscription(default, default);
        await Repository.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
        await Transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Subscription.MaxDeliveries - 1)]
    public async Task Given_DeliveriesBelowLimit_When_AddingDelivery_Then_AddsDelivery(int currentDeliveries)
    {
        SetupExistingSubscription(currentDeliveries);

        var result = await Service.AddDeliveryAsync(SubscriptionId, null, Token);

        Assert.Equal(AddDeliveryResult.Added, result);
        Repository.Received(1).AddDeliveryToASubscription(SubscriptionId, Arg.Any<DateTime>());
    }

    [Fact]
    public async Task Given_NoDate_When_AddingDelivery_Then_UsesCurrentUtcTime()
    {
        SetupExistingSubscription(0);
        DateTime? registered = null;
        Repository.AddDeliveryToASubscription(SubscriptionId, Arg.Do<DateTime>(d => registered = d));
        var before = DateTime.UtcNow;

        await Service.AddDeliveryAsync(SubscriptionId, null, Token);

        var after = DateTime.UtcNow;
        Assert.NotNull(registered);
        Assert.Equal(DateTimeKind.Utc, registered.Value.Kind);
        Assert.InRange(registered.Value, before, after);
    }

    [Fact]
    public async Task Given_DateWithNonUtcOffset_When_AddingDelivery_Then_StoresItConvertedToUtc()
    {
        SetupExistingSubscription(0);
        DateTime? registered = null;
        Repository.AddDeliveryToASubscription(SubscriptionId, Arg.Do<DateTime>(d => registered = d));
        var sent = new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.FromHours(-3));

        await Service.AddDeliveryAsync(SubscriptionId, sent, Token);

        Assert.Equal(new DateTime(2026, 11, 12, 15, 30, 0, DateTimeKind.Utc), registered);
        Assert.Equal(DateTimeKind.Utc, registered!.Value.Kind);
    }

    [Fact]
    public async Task Given_PastDate_When_AddingDelivery_Then_ReturnsAdded()
    {
        SetupExistingSubscription(0);

        var result = await Service.AddDeliveryAsync(SubscriptionId, DateTimeOffset.UtcNow.AddDays(-30), Token);

        Assert.Equal(AddDeliveryResult.Added, result);
    }

    [Fact]
    public async Task Given_ValidDelivery_When_AddingDelivery_Then_LocksBeforeCountingAndSavesBeforeCommitting()
    {
        SetupExistingSubscription(0);

        await Service.AddDeliveryAsync(SubscriptionId, null, Token);

        // Order matters: counting before the lock would allow concurrent requests to exceed the limit.
        Received.InOrder(() =>
        {
            Repository.BeginTransactionAsync(Token);
            Repository.LockByIdAsync(SubscriptionId, Token);
            Repository.CountDeliveriesAsync(SubscriptionId, Token);
            Repository.AddDeliveryToASubscription(SubscriptionId, Arg.Any<DateTime>());
            Repository.SaveChangesAsync(Token);
            Transaction.CommitAsync(Token);
        });
        await Transaction.Received(1).DisposeAsync();
    }
}
