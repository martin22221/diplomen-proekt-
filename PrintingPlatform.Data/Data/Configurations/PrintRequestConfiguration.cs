using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data.Configurations;

public class PrintRequestConfiguration : IEntityTypeConfiguration<PrintRequest>
{
    public void Configure(EntityTypeBuilder<PrintRequest> builder)
    {
        builder.HasOne(request => request.Customer)
            .WithMany()
            .HasForeignKey(request => request.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(request => request.Material)
            .WithMany()
            .HasForeignKey(request => request.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(request => request.PrintService)
            .WithMany()
            .HasForeignKey(request => request.PrintServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(request => new { request.CustomerId, request.CreatedAt });

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Request_Quantity", "[Quantity] BETWEEN 1 AND 1000"));
    }
}
