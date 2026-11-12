using LunchDeliveryManagement.Api.Data.Configuration;
using LunchDeliveryManagement.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace LunchDeliveryManagement.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Delivery> Deliveries => Set<Delivery>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SubscriptionConfiguration).Assembly);

        // Sets the schema for ALL tables to "food_delivery_schema"
        modelBuilder.HasDefaultSchema("food_delivery_schema");
    }
}
