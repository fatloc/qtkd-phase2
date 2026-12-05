using System.ComponentModel.DataAnnotations;

namespace QTKD.Api.Contracts;

public sealed record CreatePriceListRequest(
    [Required, MaxLength(40)] string PriceListCode,
    [Required, MaxLength(200)] string Name,
    Guid ContractId,
    DateOnly EffectiveFrom,
    DateOnly EffectiveTo);

public sealed record AddPriceItemRequest(
    [Required, MaxLength(40)] string ServiceCode,
    decimal UnitPrice);

public sealed record PriceListResponse(
    Guid Id,
    string PriceListCode,
    string Name,
    Guid ContractId,
    DateOnly EffectiveFrom,
    DateOnly EffectiveTo);

public sealed record PriceItemResponse(Guid Id, Guid PriceListId, string ServiceCode, decimal UnitPrice);
