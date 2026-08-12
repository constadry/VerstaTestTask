using DeliveryOrders.Web.Features.Orders.Domain;
using DeliveryOrders.Web.Features.Orders.Validation;
using DeliveryOrders.Web.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;

namespace DeliveryOrders.Web.Infrastructure.Persistence;

public sealed class DeliveryOrdersDbContext(DbContextOptions<DeliveryOrdersDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();

        order.ToTable("orders");
        order.HasKey(x => x.Id);
        order.HasIndex(x => x.Number).IsUnique();

        order.Property(x => x.Id).HasColumnName("id");
        order.Property(x => x.Number).HasColumnName("number").HasMaxLength(OrderFieldRules.OrderNumberMaxLength).IsRequired();
        order.Property(x => x.SenderCity).HasColumnName("sender_city").HasMaxLength(OrderFieldRules.CityMaxLength).IsRequired();
        order.Property(x => x.SenderAddress).HasColumnName("sender_address").HasMaxLength(OrderFieldRules.AddressMaxLength).IsRequired();
        order.Property(x => x.RecipientCity).HasColumnName("recipient_city").HasMaxLength(OrderFieldRules.CityMaxLength).IsRequired();
        order.Property(x => x.RecipientAddress).HasColumnName("recipient_address").HasMaxLength(OrderFieldRules.AddressMaxLength).IsRequired();
        order.Property(x => x.CargoWeightKg).HasColumnName("cargo_weight_kg").HasColumnType(OrderFieldRules.CargoWeightColumnType).IsRequired();
        order.Property(x => x.PickupDate).HasColumnName("pickup_date").HasColumnType("date").IsRequired();
        order.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("timestamp with time zone").IsRequired();

        var outbox = modelBuilder.Entity<OutboxMessage>();

        outbox.ToTable("outbox_messages");
        outbox.HasKey(x => x.Id);
        outbox.HasIndex(x => new { x.ProcessedAtUtc, x.OccurredAtUtc });

        outbox.Property(x => x.Id).HasColumnName("id");
        outbox.Property(x => x.Type).HasColumnName("type").HasMaxLength(100).IsRequired();
        outbox.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
        outbox.Property(x => x.OccurredAtUtc).HasColumnName("occurred_at_utc").HasColumnType("timestamp with time zone").IsRequired();
        outbox.Property(x => x.ProcessedAtUtc).HasColumnName("processed_at_utc").HasColumnType("timestamp with time zone");
        outbox.Property(x => x.Attempts).HasColumnName("attempts").IsRequired();
        outbox.Property(x => x.LastError).HasColumnName("last_error");
    }
}
