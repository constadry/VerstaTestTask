using DeliveryOrders.Web.Features.Orders.Contracts;
using DeliveryOrders.Web.Features.Orders.Domain;
using DeliveryOrders.Web.Features.Orders.Validation;
using DeliveryOrders.Web.Infrastructure.Messaging;
using DeliveryOrders.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DeliveryOrders.Web.Features.Orders.Endpoints;

public static class OrderEndpoints
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 25;
    private const int MaxPageSize = 100;

    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders");

        group.MapPost("", CreateOrderAsync)
            .WithName("CreateOrder");
        group.MapGet("", ListOrdersAsync)
            .WithName("ListOrders");
        group.MapGet("{id:guid}", GetOrderByIdAsync)
            .WithName("GetOrderById");

        return app;
    }

    private static async Task<IResult> CreateOrderAsync(
        CreateOrderRequest request,
        DeliveryOrdersDbContext db,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var validationErrors = CreateOrderValidator.Validate(request, now);
        if (validationErrors.Count > 0)
        {
            return Results.ValidationProblem(validationErrors);
        }

        var order = Order.Create(
            request.SenderCity!.Trim(),
            request.SenderAddress!.Trim(),
            request.RecipientCity!.Trim(),
            request.RecipientAddress!.Trim(),
            request.CargoWeightKg,
            request.PickupDate,
            now);
        var outboxMessage = OutboxMessage.CreateOrderCreated(order, now);

        db.Orders.Add(order);
        db.OutboxMessages.Add(outboxMessage);
        await db.SaveChangesAsync(cancellationToken);

        var response = OrderResponse.FromOrder(order);
        return Results.Created($"/api/orders/{response.Id}", response);
    }

    private static async Task<IResult> ListOrdersAsync(
        DeliveryOrdersDbContext db,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken)
    {
        var normalizedPage = Math.Max(page ?? DefaultPage, DefaultPage);
        var normalizedPageSize = Math.Clamp(pageSize ?? DefaultPageSize, DefaultPage, MaxPageSize);
        var skip = (normalizedPage - 1) * normalizedPageSize;

        var query = db.Orders.AsNoTracking();
        var orderedQuery = query
            .OrderByDescending(order => order.CreatedAtUtc)
            .ThenByDescending(order => order.Id);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await orderedQuery
            .Skip(skip)
            .Take(normalizedPageSize)
            .Select(order => new OrderResponse(
                order.Id,
                order.Number,
                order.SenderCity,
                order.SenderAddress,
                order.RecipientCity,
                order.RecipientAddress,
                order.CargoWeightKg,
                order.PickupDate,
                order.CreatedAtUtc))
            .ToArrayAsync(cancellationToken);

        return Results.Ok(new OrdersPageResponse(items, normalizedPage, normalizedPageSize, totalCount));
    }

    private static async Task<IResult> GetOrderByIdAsync(
        Guid id,
        DeliveryOrdersDbContext db,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .AsNoTracking()
            .Where(order => order.Id == id)
            .Select(order => new OrderResponse(
                order.Id,
                order.Number,
                order.SenderCity,
                order.SenderAddress,
                order.RecipientCity,
                order.RecipientAddress,
                order.CargoWeightKg,
                order.PickupDate,
                order.CreatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);

        return order is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Заказ не найден.")
            : Results.Ok(order);
    }
}
