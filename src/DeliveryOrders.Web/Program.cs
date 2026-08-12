using DeliveryOrders.Web.Features.Orders.Endpoints;
using DeliveryOrders.Web.Infrastructure.Messaging;
using DeliveryOrders.Web.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddDeliveryOrdersPersistence(builder.Configuration, builder.Environment);
builder.Services.AddDeliveryOrdersMessaging(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();

await app.InitializeDeliveryOrdersDatabaseAsync();

app.MapOrderEndpoints();
app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapGet(
    "/health/ready",
    async (DeliveryOrdersDbContext db, CancellationToken cancellationToken) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new { status = "Healthy" })
            : Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Database is unavailable."));
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
