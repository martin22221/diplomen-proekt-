using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data.Configurations;

public class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.HasOne(history => history.ChangedBy)
            .WithMany()
            .HasForeignKey(history => history.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
