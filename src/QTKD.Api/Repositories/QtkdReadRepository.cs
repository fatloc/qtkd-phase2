using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public sealed class QtkdReadRepository(QtkdDbContext db) : IQtkdReadRepository
{
    public Task<List<Customer>> GetCustomersAsync(CancellationToken cancellationToken) =>
        db.Customers.AsNoTracking()
            .OrderBy(customer => customer.CustomerCode)
            .ToListAsync(cancellationToken);

    public Task<Contract?> GetContractAsync(Guid id, CancellationToken cancellationToken) =>
        db.Contracts.AsNoTracking()
            .SingleOrDefaultAsync(contract => contract.Id == id, cancellationToken);
}
