using LunchDeliveryManagement.Api.Entities;
using NSubstitute;

namespace LunchDeliveryManagement.Api.UnitTests.Services;

public class SubscriptionServiceDeleteTests : SubscriptionServiceTestBase
{
    [Fact]
    public async Task Given_NonExistentSubscription_When_Deleting_Then_ReturnsFalseAndRemovesNothing()
    {
        Repository.GetByIdAsync(1, Token).Returns((Subscription?)null);

        var deleted = await Service.DeleteAsync(1, Token);

        Assert.False(deleted);
        Repository.DidNotReceiveWithAnyArgs().Remove(default!);
        await Repository.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Given_ExistingSubscription_When_Deleting_Then_RemovesItAndSavesChanges()
    {
        var subscription = CreateSubscription(1, deliveries: 3);
        Repository.GetByIdAsync(1, Token).Returns(subscription);

        var deleted = await Service.DeleteAsync(1, Token);

        Assert.True(deleted);
        Received.InOrder(() =>
        {
            Repository.Remove(subscription);
            Repository.SaveChangesAsync(Token);
        });
    }
}
