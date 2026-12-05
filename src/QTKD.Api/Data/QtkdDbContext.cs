using Microsoft.EntityFrameworkCore;
using QTKD.Api.Models;

namespace QTKD.Api.Data;

public sealed class QtkdDbContext(DbContextOptions<QtkdDbContext> options) : DbContext(options)
{
    public const string Schema = "qtkd";

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<PriceItem> PriceItems => Set<PriceItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        var customer = modelBuilder.Entity<Customer>();
        customer.ToTable("customers");
        customer.Property(row => row.CustomerCode).HasMaxLength(30);
        customer.Property(row => row.Name).HasMaxLength(200);
        customer.Property(row => row.TaxCode).HasMaxLength(20);
        customer.Property(row => row.Status).HasConversion<string>().HasMaxLength(20);
        customer.HasIndex(row => row.CustomerCode).IsUnique();

        var contract = modelBuilder.Entity<Contract>();
        contract.ToTable("contracts");
        contract.Property(row => row.ContractNo).HasMaxLength(40);
        contract.Property(row => row.SubmissionContent).HasMaxLength(1000);
        contract.Property(row => row.Status).HasConversion<string>().HasMaxLength(30);
        contract.HasIndex(row => row.ContractNo).IsUnique();
        contract.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(row => row.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        var priceList = modelBuilder.Entity<PriceList>();
        priceList.ToTable("price_lists");
        priceList.Property(row => row.PriceListCode).HasMaxLength(40);
        priceList.Property(row => row.Name).HasMaxLength(200);
        priceList.HasIndex(row => row.PriceListCode).IsUnique();
        priceList.HasOne<Contract>()
            .WithMany()
            .HasForeignKey(row => row.ContractId)
            .OnDelete(DeleteBehavior.Restrict);

        var priceItem = modelBuilder.Entity<PriceItem>();
        priceItem.ToTable("price_items");
        priceItem.Property(row => row.ServiceCode).HasMaxLength(40);
        priceItem.Property(row => row.UnitPrice).HasPrecision(18, 2);
        priceItem.HasOne<PriceList>()
            .WithMany()
            .HasForeignKey(row => row.PriceListId)
            .OnDelete(DeleteBehavior.Restrict);

        DemoData.AddTo(modelBuilder);
    }
}
