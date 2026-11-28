using QTKD.Api.Contracts;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public sealed class QtkdReadService(IQtkdReadRepository repository)
{
    public async Task<IReadOnlyList<CustomerResponse>> GetCustomersAsync(CancellationToken cancellationToken)
    {
        var customers = await repository.GetCustomersAsync(cancellationToken);
        return customers.ConvertAll(customer =>
            new CustomerResponse(customer.Id, customer.CustomerCode, customer.Name, customer.Status.ToString()));
    }

    public async Task<ContractResponse?> GetContractAsync(Guid id, CancellationToken cancellationToken)
    {
        var contract = await repository.GetContractAsync(id, cancellationToken);
        if (contract is null)
        {
            return null;
        }

        return new ContractResponse(
            contract.Id,
            contract.ContractNo,
            contract.CustomerId,
            contract.StartDate,
            contract.EndDate,
            contract.Status.ToString());
    }
}
