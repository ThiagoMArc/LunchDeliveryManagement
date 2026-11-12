using LunchDeliveryManagement.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LunchDeliveryManagement.Api.Data.Configuration;

public class Deliveryconfiguration : IEntityTypeConfiguration<Delivery>
{
    public void Configure(EntityTypeBuilder<Delivery> builder)
    {
        builder.ToTable("deliveries");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.CreatedAt)
               .IsRequired()
               .HasColumnType("timestamp with time zone");

        builder.HasOne(b => b.Subscription)
               .WithMany(b => b.Deliveries)
               .HasForeignKey(b => b.SubscriptionId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
