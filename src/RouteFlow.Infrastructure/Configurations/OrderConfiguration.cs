using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RouteFlow.Domain.Order;

namespace RouteFlow.Infrastructure.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .ValueGeneratedOnAdd();

        builder.Property(o => o.RecipientName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(o => o.RecipientPhone)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(o => o.Address)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(o => o.Latitude)
            .IsRequired();

        builder.Property(o => o.Longitude)
            .IsRequired();

        builder.Property(o => o.Weight)
            .IsRequired()
            .HasPrecision(18, 3);

        builder.Property(o => o.DeadlineTime)
            .IsRequired();

        builder.Property(o => o.Comment)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(o => o.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(o => o.CreatedBy)
            .IsRequired();

        builder.Property(o => o.CreatedAt)
            .IsRequired();

        builder.Property(o => o.UpdatedAt)
            .IsRequired();

        builder.HasIndex(o => new
        {
            o.Status,
            o.DeadlineTime
        });

        builder.HasIndex(o => o.CreatedBy);
    }
}