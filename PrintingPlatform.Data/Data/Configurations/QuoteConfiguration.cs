using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data.Configurations;

public class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> builder)
    {
        builder.HasIndex(quote => quote.PrintRequestId).IsUnique();

        builder.HasOne(quote => quote.PrintRequest)
            .WithMany()
            .HasForeignKey(quote => quote.PrintRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(quote => quote.TotalPrice).HasPrecision(10, 2);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Quote_Price", "[TotalPrice] > 0");
            table.HasCheckConstraint("CK_Quote_Days", "[ProductionDays] BETWEEN 1 AND 365");
        });
    }
}
