using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<PrintService> PrintServices => Set<PrintService>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<PrintRequest> PrintRequests => Set<PrintRequest>();
    public DbSet<ModelFile> ModelFiles => Set<ModelFile>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Всяка конфигурация описва връзките и ограниченията на един модел.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
