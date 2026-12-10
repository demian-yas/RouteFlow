using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RouteFlow.Domain.Delivery;
using RouteFlow.Domain.Order;

namespace RouteFlow.Infrastructure.Configurations;

public class DeliveryStopConfiguration : IEntityTypeConfiguration<DeliveryStop>
{
    public void Configure(EntityTypeBuilder<DeliveryStop> builder)
    {
        builder.ToTable("delivery_stops");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .ValueGeneratedOnAdd();

        builder.Property(s => s.DeliveryRouteId)
            .IsRequired();

        builder.Property(s => s.OrderId)
            .IsRequired();

        builder.Property(s => s.SequenceNumber)
            .IsRequired();

        builder.Property(s => s.ArrivalTime)
            .IsRequired();

        builder.Property(s => s.CompletionTime)
            .IsRequired();

        builder.Property(s => s.ActualCompletionTime)
            .IsRequired(false);

        builder.Ignore(s => s.IsCompleted);
        
        builder.HasOne<Order>()
            .WithMany()
            .HasForeignKey(s => s.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasIndex(s => new
        {
            s.DeliveryRouteId,
            s.SequenceNumber
        }).IsUnique();

        builder.HasIndex(s => new
        {
            s.DeliveryRouteId,
            s.OrderId
        }).IsUnique();

        builder.HasIndex(s => s.OrderId);
    }
}