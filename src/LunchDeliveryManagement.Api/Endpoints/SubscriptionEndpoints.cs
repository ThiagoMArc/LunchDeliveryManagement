using LunchDeliveryManagement.Api.Common.Pagination;
using LunchDeliveryManagement.Api.Dtos;
using LunchDeliveryManagement.Api.Entities;
using LunchDeliveryManagement.Api.Services;
using LunchDeliveryManagement.Api.Services.Interface;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LunchDeliveryManagement.Api.Endpoints;

public static class SubscriptionEndpoints
{
    private const int DefaultPageSize = 20;

    public static IEndpointRouteBuilder MapSubscriptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/subscriptions").WithTags("Subscriptions");

        group.MapPost("/", CreateAsync)
            .WithName("CreateSubscription")
            .WithSummary("Create a subscription")
            .WithDescription("Creates a new subscription. Name is required (max 100 chars) and description is required (max 500 chars).")
            .ProducesValidationProblem();

        group.MapGet("/", GetPagedAsync)
            .WithName("GetSubscriptions")
            .WithSummary("List subscriptions (paged)")
            .WithDescription(
                "Returns subscriptions ordered by id, each with its deliveries. " +
                "pageNumber starts at 1; pageSize defaults to 20 and is capped at 100. " +
                "name filters by a case-insensitive partial match.");

        group.MapGet("/{id:long}", GetByIdAsync)
            .WithName("GetSubscriptionById")
            .WithSummary("Get a subscription by id")
            .WithDescription("Returns the subscription with its deliveries and deliveryCount (number of registered deliveries), or 404 if it does not exist.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:long}/deliveries", AddDeliveryAsync)
            .WithName("AddDeliveryToSubscription")
            .WithSummary("Register a delivery for a subscription")
            .WithDescription(
                "Registers a new delivery. The body is optional: createdAt (ISO 8601, e.g. 2026-11-12T12:30:00-03:00) " +
                "sets the delivery date and defaults to the current UTC time when omitted. " +
                $"A subscription can have at most {Subscription.MaxDeliveries} deliveries; " +
                "beyond that the request fails with 409. Returns 400 if createdAt is in the future " +
                "and 404 if the subscription does not exist.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:long}", DeleteAsync)
            .WithName("DeleteSubscription")
            .WithSummary("Delete a subscription")
            .WithDescription("Deletes the subscription and all of its deliveries. Returns 404 if it does not exist.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Created<SubscriptionResponse>> CreateAsync(
        CreateSubscriptionRequest request,
        ISubscriptionService service,
        CancellationToken cancellationToken)
    {
        var subscription = await service.CreateAsync(request, cancellationToken);

        return TypedResults.Created($"/subscriptions/{subscription.Id}", subscription);
    }

    private static async Task<Ok<PagedResult<SubscriptionResponse>>> GetPagedAsync(
        ISubscriptionService service,
        CancellationToken cancellationToken,
        int pageNumber = 1,
        int pageSize = DefaultPageSize,
        string? name = null)
    {
        var page = await service.GetPagedAsync(pageNumber, pageSize, name, cancellationToken);

        return TypedResults.Ok(page);
    }

    private static async Task<Results<Ok<SubscriptionResponse>, ProblemHttpResult>> GetByIdAsync(
        long id,
        ISubscriptionService service,
        CancellationToken cancellationToken)
    {
        var subscription = await service.GetByIdAsync(id, cancellationToken);

        return subscription is null
            ? SubscriptionNotFound(id)
            : TypedResults.Ok(subscription);
    }

    private static async Task<Results<NoContent, ValidationProblem, ProblemHttpResult>> AddDeliveryAsync(
        long id,
        AddDeliveryRequest? request,
        ISubscriptionService service,
        CancellationToken cancellationToken)
    {
        var result = await service.AddDeliveryAsync(id, request?.CreatedAt, cancellationToken);

        return result switch
        {
            AddDeliveryResult.Added => TypedResults.NoContent(),
            AddDeliveryResult.DateInFuture => TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["createdAt"] = [$"The date {request!.CreatedAt:O} is in the future and is therefore invalid."]
                }),
            AddDeliveryResult.SubscriptionNotFound => SubscriptionNotFound(id),
            AddDeliveryResult.LimitReached => TypedResults.Problem(
                title: "Delivery limit reached",
                detail: $"Subscription {id} already has the maximum of {Subscription.MaxDeliveries} deliveries.",
                statusCode: StatusCodes.Status409Conflict),
            _ => throw new InvalidOperationException($"Unhandled {nameof(AddDeliveryResult)}: {result}")
        };
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        long id,
        ISubscriptionService service,
        CancellationToken cancellationToken)
    {
        var deleted = await service.DeleteAsync(id, cancellationToken);

        return deleted
            ? TypedResults.NoContent()
            : SubscriptionNotFound(id);
    }

    private static ProblemHttpResult SubscriptionNotFound(long id) =>
        TypedResults.Problem(
            title: "Subscription not found",
            detail: $"Subscription {id} was not found.",
            statusCode: StatusCodes.Status404NotFound);
}
