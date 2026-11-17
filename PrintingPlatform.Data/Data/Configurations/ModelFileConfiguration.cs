using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data.Configurations;

public class ModelFileConfiguration : IEntityTypeConfiguration<ModelFile>
{
    public void Configure(EntityTypeBuilder<ModelFile> builder)
    {
        builder.HasIndex(file => file.StorageKey).IsUnique();

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_File_Size", "[SizeBytes] BETWEEN 1 AND 20971520"));
    }
}
