namespace DeliveryOrders.Web.Features.Orders.Contracts;

public sealed record OrdersPageResponse(
    OrderResponse[] Items,
    int Page,
    int PageSize,
    int TotalCount);
