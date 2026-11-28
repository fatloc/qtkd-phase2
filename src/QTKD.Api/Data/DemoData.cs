using Microsoft.EntityFrameworkCore;
using QTKD.Api.Models;

namespace QTKD.Api.Data;

internal static class DemoData
{
    public static void AddTo(ModelBuilder modelBuilder)
    {
        var customerId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        var contractId = Guid.Parse("20000000-0000-0000-0000-000000000001");
        var priceListId = Guid.Parse("30000000-0000-0000-0000-000000000001");

        modelBuilder.Entity<Customer>().HasData(
            new Customer
            {
                Id = customerId,
                CustomerCode = "KH001",
                Name = "Công ty Minh Phát",
                TaxCode = "0000000001"
            },
            new Customer
            {
                Id = Guid.Parse("10000000-0000-0000-0000-000000000002"),
                CustomerCode = "KH002",
                Name = "Công ty An Hải",
                TaxCode = "0000000002"
            });

        modelBuilder.Entity<Contract>().HasData(new Contract
        {
            Id = contractId,
            ContractNo = "HD-2026-018",
            CustomerId = customerId,
            StartDate = new DateOnly(2026, 10, 1),
            EndDate = new DateOnly(2027, 9, 30),
            Status = ContractStatus.Draft
        });

        modelBuilder.Entity<PriceList>().HasData(new PriceList
        {
            Id = priceListId,
            PriceListCode = "BG-2026-018",
            Name = "Bảng giá dịch vụ cảng Minh Phát",
            ContractId = contractId,
            EffectiveFrom = new DateOnly(2026, 10, 1),
            EffectiveTo = new DateOnly(2027, 9, 30)
        });

        modelBuilder.Entity<PriceItem>().HasData(
            new PriceItem
            {
                Id = Guid.Parse("40000000-0000-0000-0000-000000000001"),
                PriceListId = priceListId,
                ServiceCode = "BOC-XEP",
                UnitPrice = 650_000m
            },
            new PriceItem
            {
                Id = Guid.Parse("40000000-0000-0000-0000-000000000002"),
                PriceListId = priceListId,
                ServiceCode = "LUU-KHO",
                UnitPrice = 180_000m
            });
    }
}
