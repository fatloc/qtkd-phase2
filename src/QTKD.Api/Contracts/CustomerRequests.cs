using System.ComponentModel.DataAnnotations;

namespace QTKD.Api.Contracts;

public sealed record CreateCustomerRequest(
    [Required, MaxLength(30)] string CustomerCode,
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(20)] string TaxCode);

public sealed record UpdateCustomerRequest(
    [Required, MaxLength(30)] string CustomerCode,
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(20)] string TaxCode,
    [Required] string Status);
