using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QTKD.Api.Contracts;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SaveContractRequest(
    [Required, MaxLength(40)] string ContractNo,
    Guid CustomerId,
    DateOnly StartDate,
    DateOnly EndDate,
    [MaxLength(1000)] string? SubmissionContent);
