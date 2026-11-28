namespace QTKD.Api.Models;

public sealed class PriceList
{
    public Guid Id { get; set; }
    public required string PriceListCode { get; set; }
    public required string Name { get; set; }
    public Guid ContractId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly EffectiveTo { get; set; }
}
