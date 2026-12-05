using QTKD.Api.Contracts;
using QTKD.Api.Errors;
using QTKD.Api.Models;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public sealed class CustomerService(IQtkdRepository repository)
{
    public async Task<IReadOnlyList<CustomerResponse>> GetAllAsync(CancellationToken ct) =>
        (await repository.GetCustomersAsync(ct)).ConvertAll(ToResponse);

    public async Task<CustomerResponse> GetAsync(Guid id, CancellationToken ct) =>
        ToResponse(await FindAsync(id, ct));

    public async Task<CustomerResponse> CreateAsync(CreateCustomerRequest request, CancellationToken ct)
    {
        var customer = new Customer
        {
            CustomerCode = request.CustomerCode.Trim().ToUpperInvariant(),
            Name = request.Name.Trim(),
            TaxCode = request.TaxCode.Trim()
        };

        repository.Add(customer);
        await repository.SaveAsync(ct);
        return ToResponse(customer);
    }

    public async Task<CustomerResponse> UpdateAsync(Guid id, UpdateCustomerRequest request, CancellationToken ct)
    {
        var customer = await FindAsync(id, ct);
        var status = request.Status.Trim() switch
        {
            nameof(CustomerStatus.Active) => CustomerStatus.Active,
            nameof(CustomerStatus.Suspended) => CustomerStatus.Suspended,
            _ => throw new ApiRuleException(StatusCodes.Status400BadRequest, "invalid_customer_status",
                "Customer status must be Active or Suspended.")
        };

        customer.CustomerCode = request.CustomerCode.Trim().ToUpperInvariant();
        customer.Name = request.Name.Trim();
        customer.TaxCode = request.TaxCode.Trim();
        customer.Status = status;
        await repository.SaveAsync(ct);
        return ToResponse(customer);
    }

    private async Task<Customer> FindAsync(Guid id, CancellationToken ct) =>
        await repository.FindCustomerAsync(id, ct) ??
        throw new ApiRuleException(StatusCodes.Status404NotFound, "customer_not_found", "Customer not found.");

    private static CustomerResponse ToResponse(Customer customer) =>
        new(customer.Id, customer.CustomerCode, customer.Name, customer.Status.ToString());
}
