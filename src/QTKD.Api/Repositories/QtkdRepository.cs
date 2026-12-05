using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public sealed class QtkdRepository(QtkdDbContext db) : IQtkdRepository
{
    public Task<List<Customer>> GetCustomersAsync(CancellationToken cancellationToken) =>
        db.Customers.AsNoTracking().OrderBy(customer => customer.CustomerCode).ToListAsync(cancellationToken);

    public Task<Customer?> FindCustomerAsync(Guid id, CancellationToken cancellationToken) =>
        db.Customers.SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);

    public async Task<Customer?> LockCustomerForShareAsync(Guid id, CancellationToken cancellationToken)
    {
        var rows = await db.Customers.FromSql($"""
            SELECT * FROM qtkd.customers WHERE "Id" = {id} FOR SHARE
            """).AsNoTracking().ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    public void Add(Customer customer) => db.Customers.Add(customer);

    public Task<Contract?> FindContractAsync(Guid id, CancellationToken cancellationToken) =>
        db.Contracts.AsNoTracking().SingleOrDefaultAsync(contract => contract.Id == id, cancellationToken);

    public async Task<Contract?> LockContractForUpdateAsync(Guid id, CancellationToken cancellationToken)
    {
        var rows = await db.Contracts.FromSql($"""
            SELECT * FROM qtkd.contracts WHERE "Id" = {id} FOR UPDATE
            """).ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    public void Add(Contract contract) => db.Contracts.Add(contract);

    public Task<List<PriceList>> GetPriceListsAsync(CancellationToken cancellationToken) =>
        db.PriceLists.AsNoTracking().OrderBy(list => list.PriceListCode).ToListAsync(cancellationToken);

    public Task<PriceList?> FindPriceListAsync(Guid id, CancellationToken cancellationToken) =>
        db.PriceLists.AsNoTracking().SingleOrDefaultAsync(list => list.Id == id, cancellationToken);

    public void Add(PriceList priceList) => db.PriceLists.Add(priceList);

    public Task<List<PriceItem>> GetPriceItemsAsync(Guid priceListId, CancellationToken cancellationToken) =>
        db.PriceItems.AsNoTracking().Where(item => item.PriceListId == priceListId)
            .OrderBy(item => item.ServiceCode).ThenBy(item => item.Id).ToListAsync(cancellationToken);

    public Task<PriceItem?> FindPriceItemAsync(Guid priceListId, Guid id, CancellationToken cancellationToken) =>
        db.PriceItems.AsNoTracking()
            .SingleOrDefaultAsync(item => item.PriceListId == priceListId && item.Id == id, cancellationToken);

    public void Add(PriceItem item) => db.PriceItems.Add(item);

    public async Task SaveAsync(CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);

    public async Task<T> InTransactionAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await action();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
