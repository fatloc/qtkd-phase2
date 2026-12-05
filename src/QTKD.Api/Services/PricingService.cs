using QTKD.Api.Contracts;
using QTKD.Api.Errors;
using QTKD.Api.Models;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public sealed class PricingService(IQtkdRepository repository)
{
    public async Task<IReadOnlyList<PriceListResponse>> GetListsAsync(CancellationToken ct) =>
        (await repository.GetPriceListsAsync(ct)).ConvertAll(ToResponse);

    public async Task<PriceListResponse> GetListAsync(Guid id, CancellationToken ct) =>
        ToResponse(await FindListAsync(id, ct));

    public async Task<PriceListResponse> CreateListAsync(CreatePriceListRequest request, CancellationToken ct)
    {
        if (request.EffectiveFrom == default || request.EffectiveTo == default || request.EffectiveFrom > request.EffectiveTo)
        {
            throw new ApiRuleException(StatusCodes.Status400BadRequest, "invalid_price_list_dates",
                "Both dates are required and the start date must be on or before the end date.");
        }

        if (await repository.FindContractAsync(request.ContractId, ct) is null)
        {
            throw new ApiRuleException(StatusCodes.Status400BadRequest, "invalid_price_list_contract",
                "Select an existing contract for the price list.");
        }

        var list = new PriceList
        {
            PriceListCode = request.PriceListCode.Trim().ToUpperInvariant(),
            Name = request.Name.Trim(),
            ContractId = request.ContractId,
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo
        };

        repository.Add(list);
        await repository.SaveAsync(ct);
        return ToResponse(list);
    }

    public async Task<IReadOnlyList<PriceItemResponse>> GetItemsAsync(Guid listId, CancellationToken ct)
    {
        await FindListAsync(listId, ct);
        return (await repository.GetPriceItemsAsync(listId, ct)).ConvertAll(ToResponse);
    }

    public async Task<PriceItemResponse> GetItemAsync(Guid listId, Guid itemId, CancellationToken ct)
    {
        var item = await repository.FindPriceItemAsync(listId, itemId, ct) ??
            throw new ApiRuleException(StatusCodes.Status404NotFound, "price_item_not_found",
                "Price item not found in this price list.");
        return ToResponse(item);
    }

    public async Task<PriceItemResponse> AddItemAsync(Guid listId, AddPriceItemRequest request, CancellationToken ct)
    {
        await FindListAsync(listId, ct);
        if (request.UnitPrice < 0.01m || request.UnitPrice > 9999999999999999.99m ||
            decimal.Round(request.UnitPrice, 2) != request.UnitPrice)
        {
            throw new ApiRuleException(StatusCodes.Status400BadRequest, "invalid_unit_price",
                "Unit price must be positive and fit numeric(18,2).");
        }

        var item = new PriceItem
        {
            PriceListId = listId,
            ServiceCode = request.ServiceCode.Trim().ToUpperInvariant(),
            UnitPrice = request.UnitPrice
        };

        repository.Add(item);
        await repository.SaveAsync(ct);
        return ToResponse(item);
    }

    private async Task<PriceList> FindListAsync(Guid id, CancellationToken ct) =>
        await repository.FindPriceListAsync(id, ct) ??
        throw new ApiRuleException(StatusCodes.Status404NotFound, "price_list_not_found", "Price list not found.");

    private static PriceListResponse ToResponse(PriceList list) =>
        new(list.Id, list.PriceListCode, list.Name, list.ContractId, list.EffectiveFrom, list.EffectiveTo);

    private static PriceItemResponse ToResponse(PriceItem item) =>
        new(item.Id, item.PriceListId, item.ServiceCode, item.UnitPrice);
}
