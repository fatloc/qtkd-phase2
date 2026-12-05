namespace QTKD.Api.Models;

public sealed class Contract
{
    public Guid Id { get; set; }
    public required string ContractNo { get; set; }
    public Guid CustomerId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Draft;
    public string? SubmissionContent { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
}

public enum ContractStatus
{
    Draft,
    PendingApproval,
    RevisionRequested
}
