using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public interface IQtkdReadRepository
{
    Task<List<Customer>> GetCustomersAsync(CancellationToken cancellationToken);
    Task<Contract?> GetContractAsync(Guid id, CancellationToken cancellationToken);
}
