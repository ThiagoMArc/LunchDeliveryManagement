using LunchDeliveryManagement.Api.Dtos;
using LunchDeliveryManagement.Api.Entities;
using NSubstitute;

namespace LunchDeliveryManagement.Api.UnitTests.Services;

public class SubscriptionServiceCreateTests : SubscriptionServiceTestBase
{
    [Fact]
    public async Task Given_ValidRequest_When_Creating_Then_PersistsRequestDataWithUtcCreationDate()
    {
        Subscription? added = null;
        Repository.Add(Arg.Do<Subscription>(s => added = s));
        var before = DateTime.UtcNow;

        await Service.CreateAsync(new CreateSubscriptionRequest("Plano Mensal", "20 almoços"), Token);

        var after = DateTime.UtcNow;
        Assert.NotNull(added);
        Assert.Equal("Plano Mensal", added.Name);
        Assert.Equal("20 almoços", added.Description);
        Assert.Equal(DateTimeKind.Utc, added.CreatedAt.Kind);
        Assert.InRange(added.CreatedAt, before, after);
    }

    [Fact]
    public async Task Given_ValidRequest_When_Creating_Then_AddsBeforeSavingChanges()
    {
        await Service.CreateAsync(new CreateSubscriptionRequest("Plano", "Desc"), Token);

        Received.InOrder(() =>
        {
            Repository.Add(Arg.Any<Subscription>());
            Repository.SaveChangesAsync(Token);
        });
    }

    [Fact]
    public async Task Given_ValidRequest_When_Creating_Then_DoesNotCreateDeliveries()
    {
        var response = await Service.CreateAsync(new CreateSubscriptionRequest("Plano", "Desc"), Token);

        Assert.Equal(0, response.DeliveryCount);
        Assert.Empty(response.Deliveries);
        Repository.DidNotReceiveWithAnyArgs().AddDeliveryToASubscription(default, default);
    }

    [Fact]
    public async Task Given_IdAssignedOnSave_When_Creating_Then_ReturnsAssignedId()
    {
        Subscription? added = null;
        Repository.Add(Arg.Do<Subscription>(s => added = s));
        // Simulates the database assigning the identity value during SaveChanges.
        Repository.SaveChangesAsync(Token).Returns(_ =>
        {
            added!.Id = 42;
            return 1;
        });

        var response = await Service.CreateAsync(new CreateSubscriptionRequest("Plano", "Desc"), Token);

        Assert.Equal(42, response.Id);
        Assert.Equal("Plano", response.Name);
        Assert.Equal("Desc", response.Description);
    }
}
