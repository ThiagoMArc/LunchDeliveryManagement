using LunchDeliveryManagement.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LunchDeliveryManagement.Api.Data.Configuration;

public class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Name)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(b => b.Description)
               .IsRequired()
               .HasMaxLength(500);

        builder.Property(b => b.CreatedAt)
               .IsRequired()
               .HasColumnType("timestamp with time zone");
    }
}
