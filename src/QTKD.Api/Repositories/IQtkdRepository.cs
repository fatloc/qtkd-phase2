using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public interface IQtkdRepository
{
    Task<List<Customer>> GetCustomersAsync(CancellationToken cancellationToken);
    Task<Customer?> FindCustomerAsync(Guid id, CancellationToken cancellationToken);
    Task<Customer?> LockCustomerForShareAsync(Guid id, CancellationToken cancellationToken);
    void Add(Customer customer);
    Task<Contract?> FindContractAsync(Guid id, CancellationToken cancellationToken);
    Task<Contract?> LockContractForUpdateAsync(Guid id, CancellationToken cancellationToken);
    void Add(Contract contract);
    Task<List<PriceList>> GetPriceListsAsync(CancellationToken cancellationToken);
    Task<PriceList?> FindPriceListAsync(Guid id, CancellationToken cancellationToken);
    void Add(PriceList priceList);
    Task<List<PriceItem>> GetPriceItemsAsync(Guid priceListId, CancellationToken cancellationToken);
    Task<PriceItem?> FindPriceItemAsync(Guid priceListId, Guid id, CancellationToken cancellationToken);
    void Add(PriceItem item);
    Task SaveAsync(CancellationToken cancellationToken);
    Task<T> InTransactionAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken);
}
