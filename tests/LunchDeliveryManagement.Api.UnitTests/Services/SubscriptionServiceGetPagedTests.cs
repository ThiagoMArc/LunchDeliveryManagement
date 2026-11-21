using System.Data;
using System.Linq.Expressions;
using LunchDeliveryManagement.Api.Common.Pagination;
using LunchDeliveryManagement.Api.Entities;
using NSubstitute;

namespace LunchDeliveryManagement.Api.UnitTests.Services;

public class SubscriptionServiceGetPagedTests : SubscriptionServiceTestBase
{
    private Expression<Func<Subscription, bool>>? _capturedPredicate;

    private void SetupPage(params Subscription[] items) =>
        Repository
            .GetPagedAsync(
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Do<Expression<Func<Subscription, bool>>?>(p => _capturedPredicate = p),
                Arg.Any<CancellationToken>())
            .Returns(call => new PagedResult<Subscription>(items, call.ArgAt<int>(0), call.ArgAt<int>(1), TotalCount: 57));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Given_NoName_When_GettingPaged_Then_DoesNotFilter(string? name)
    {
        SetupPage();

        await Service.GetPagedAsync(1, 20, name, Token);

        Assert.Null(_capturedPredicate);
    }

    [Theory]
    [InlineData("plano")]
    [InlineData("PLANO")]
    [InlineData("  PlAnO  ")]
    [InlineData("mensal")]
    public async Task Given_Name_When_GettingPaged_Then_FiltersByPartialCaseInsensitiveMatch(string name)
    {
        SetupPage();

        await Service.GetPagedAsync(1, 20, name, Token);

        Assert.NotNull(_capturedPredicate);
        var matches = _capturedPredicate.Compile();
        Assert.True(matches(CreateSubscription(1, "Plano Mensal")));
        Assert.False(matches(CreateSubscription(2, "Assinatura Semanal")));
    }

    [Fact]
    public async Task Given_PagingArguments_When_GettingPaged_Then_PassesThemToRepository()
    {
        SetupPage();

        await Service.GetPagedAsync(3, 15, null, Token);

        await Repository.Received(1).GetPagedAsync(3, 15, null, Token);
    }

    [Fact]
    public async Task Given_RepositoryPage_When_GettingPaged_Then_PreservesPageMetadata()
    {
        SetupPage(CreateSubscription(1));

        var result = await Service.GetPagedAsync(2, 10, null, Token);

        Assert.Equal(2, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(57, result.TotalCount);
    }

    [Fact]
    public async Task Given_SubscriptionWithoutCount_When_GettingPaged_Then_MapsDeliveryCountDefaultingToZero()
    {
        SetupPage(CreateSubscription(1, deliveries: 1), CreateSubscription(2), CreateSubscription(3, deliveries: 1));
        // Subscription 2 has no deliveries, so it is absent from the repository result.
        Repository
            .CountDeliveriesAsync(Arg.Any<IReadOnlyCollection<long>>(), Token)
            .Returns(new Dictionary<long, int> { [1] = 4, [3] = 20 });

        var result = await Service.GetPagedAsync(1, 20, null, Token);

        Assert.Equal([1L, 2L, 3L], result.Items.Select(i => i.Id));
        Assert.Equal([4, 0, 20], result.Items.Select(i => i.DeliveryCount));
    }

    [Fact]
    public async Task Given_PageWithSeveralItems_When_GettingPaged_Then_CountsDeliveriesInSingleCall()
    {
        SetupPage(CreateSubscription(5), CreateSubscription(9));
        Repository.CountDeliveriesAsync(Arg.Any<IReadOnlyCollection<long>>(), Token).Returns(new Dictionary<long, int>());

        await Service.GetPagedAsync(1, 20, null, Token);

        await Repository.Received(1).CountDeliveriesAsync(
            Arg.Is<IReadOnlyCollection<long>>(ids => ids.SequenceEqual(new long[] { 5, 9 })),
            Token);
        await Repository.DidNotReceive().CountDeliveriesAsync(Arg.Any<long>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_EmptyPage_When_GettingPaged_Then_SkipsDeliveryCountQuery()
    {
        SetupPage();

        var result = await Service.GetPagedAsync(1, 20, null, Token);

        Assert.Empty(result.Items);
        await Repository.DidNotReceive().CountDeliveriesAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_NonEmptyPage_When_GettingPaged_Then_ReadsInsideRepeatableReadTransactionAndCommits()
    {
        SetupPage(CreateSubscription(1));
        Repository.CountDeliveriesAsync(Arg.Any<IReadOnlyCollection<long>>(), Token).Returns(new Dictionary<long, int>());

        await Service.GetPagedAsync(1, 20, null, Token);

        Received.InOrder(() =>
        {
            Repository.BeginTransactionAsync(IsolationLevel.RepeatableRead, Token);
            Repository.GetPagedAsync(1, 20, null, Token);
            Repository.CountDeliveriesAsync(Arg.Any<IReadOnlyCollection<long>>(), Token);
            Transaction.CommitAsync(Token);
        });
        await Transaction.Received(1).DisposeAsync();
    }
}
