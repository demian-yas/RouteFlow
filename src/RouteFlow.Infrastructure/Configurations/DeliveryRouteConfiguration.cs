using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RouteFlow.Domain.Delivery;
using RouteFlow.Domain.Vehicle;
using RouteFlow.Domain.Warehouse;

namespace RouteFlow.Infrastructure.Configurations;

public class DeliveryRouteConfiguration : IEntityTypeConfiguration<DeliveryRoute>
{
    public void Configure(EntityTypeBuilder<DeliveryRoute> builder)
    {
        builder.ToTable("delivery_routes");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .ValueGeneratedOnAdd();

        builder.Property(r => r.VehicleId)
            .IsRequired();

        builder.Property(r => r.DriverId)
            .IsRequired();

        builder.Property(r => r.WarehouseId)
            .IsRequired();

        builder.Property(r => r.CreatedBy)
            .IsRequired();

        builder.Property(r => r.TotalWeight)
            .HasPrecision(18, 3)
            .IsRequired();

        builder.Property(r => r.TotalDistance)
            .IsRequired();

        builder.Ignore(r => r.TotalTime);

        builder.Property(r => r.DepartureTime)
            .IsRequired();

        builder.Property(r => r.ReturnTime)
            .IsRequired();

        builder.Property(r => r.ActualDepartureTime)
            .IsRequired(false);

        builder.Property(r => r.ActualReturnTime)
            .IsRequired(false);

        builder.Property(r => r.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(r => r.CreatedAt)
            .IsRequired();

        builder.Property(r => r.UpdatedAt)
            .IsRequired();

        builder.HasOne<Vehicle>()
            .WithMany()
            .HasForeignKey(r => r.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(r => r.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasMany(r => r.Stops)
            .WithOne()
            .HasForeignKey(s => s.DeliveryRouteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(r => r.Stops)
            .HasField("_stops")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        
        builder.HasIndex(r => new
        {
            r.VehicleId,
            r.Status,
            r.DepartureTime
        });

        builder.HasIndex(r => new
        {
            r.DriverId,
            r.Status,
            r.DepartureTime
        });

        builder.HasIndex(r => r.CreatedBy);
    }
}