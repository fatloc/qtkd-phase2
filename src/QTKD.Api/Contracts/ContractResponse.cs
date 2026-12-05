namespace QTKD.Api.Contracts;

public sealed record ContractResponse(
    Guid Id,
    string ContractNo,
    Guid CustomerId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    string? SubmissionContent,
    DateTimeOffset? SubmittedAt);
