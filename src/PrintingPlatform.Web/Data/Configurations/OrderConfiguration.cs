using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasIndex(order => order.QuoteId).IsUnique();

        builder.HasOne(order => order.Quote)
            .WithMany()
            .HasForeignKey(order => order.QuoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(order => order.AgreedTotal).HasPrecision(10, 2);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Order_Total", "[AgreedTotal] > 0"));
    }
}
