namespace QTKD.Api.Contracts;

public sealed record CustomerResponse(Guid Id, string CustomerCode, string Name, string Status);
