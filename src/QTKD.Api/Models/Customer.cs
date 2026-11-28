namespace QTKD.Api.Models;

public sealed class Customer
{
    public Guid Id { get; set; }
    public required string CustomerCode { get; set; }
    public required string Name { get; set; }
    public required string TaxCode { get; set; }
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;
}

public enum CustomerStatus
{
    Active,
    Suspended
}
