using QTKD.Api.Contracts;
using QTKD.Api.Errors;
using QTKD.Api.Models;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public sealed class ContractService(IQtkdRepository repository, TimeProvider clock)
{
    public async Task<ContractResponse?> GetAsync(Guid id, CancellationToken ct)
    {
        var contract = await repository.FindContractAsync(id, ct);
        return contract is null ? null : ToResponse(contract);
    }

    public Task<ContractResponse> CreateAsync(SaveContractRequest request, CancellationToken ct) =>
        repository.InTransactionAsync(async () =>
        {
            await ValidateDraftAsync(request, ct);
            var contract = new Contract { ContractNo = request.ContractNo.Trim().ToUpperInvariant() };
            ApplyDraft(contract, request);
            repository.Add(contract);
            await repository.SaveAsync(ct);
            return ToResponse(contract);
        }, ct);

    public Task<ContractResponse> UpdateAsync(Guid id, SaveContractRequest request, CancellationToken ct) =>
        repository.InTransactionAsync(async () =>
        {
            var contract = await LockAsync(id, ct);
            if (contract.Status is not (ContractStatus.Draft or ContractStatus.RevisionRequested))
            {
                throw new ApiRuleException(StatusCodes.Status409Conflict, "contract_not_editable",
                    "CTR-01 allows editing only in Draft or RevisionRequested.");
            }

            await ValidateDraftAsync(request, ct);
            contract.ContractNo = request.ContractNo.Trim().ToUpperInvariant();
            ApplyDraft(contract, request);
            await repository.SaveAsync(ct);
            return ToResponse(contract);
        }, ct);

    public Task<ContractResponse> SubmitAsync(Guid id, CancellationToken ct) =>
        repository.InTransactionAsync(async () =>
        {
            var contract = await LockAsync(id, ct);
            if (contract.Status == ContractStatus.PendingApproval)
            {
                throw new ApiRuleException(StatusCodes.Status409Conflict, "contract_already_submitted",
                    "The contract is already pending approval.");
            }

            if (contract.Status != ContractStatus.Draft)
            {
                throw new ApiRuleException(StatusCodes.Status409Conflict, "contract_not_submittable",
                    "Only a Draft contract can be submitted.");
            }

            var errors = await CheckCustomerAndDatesAsync(contract.CustomerId, contract.StartDate, contract.EndDate, ct);
            if (string.IsNullOrWhiteSpace(contract.SubmissionContent))
            {
                errors["submissionContent"] = ["Add the service scope before submitting the contract."];
            }

            if (errors.Count > 0)
            {
                throw new ApiRuleException(StatusCodes.Status422UnprocessableEntity, "ctr_02_not_met",
                    "CTR-02 submission requirements are not met.", errors);
            }

            // The persisted timestamp is the submission marker for the week 6 demo.
            contract.Status = ContractStatus.PendingApproval;
            var now = clock.GetUtcNow();
            contract.SubmittedAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
            await repository.SaveAsync(ct);
            return ToResponse(contract);
        }, ct);

    private async Task<Contract> LockAsync(Guid id, CancellationToken ct) =>
        await repository.LockContractForUpdateAsync(id, ct) ??
        throw new ApiRuleException(StatusCodes.Status404NotFound, "contract_not_found", "Contract not found.");

    private async Task ValidateDraftAsync(SaveContractRequest request, CancellationToken ct)
    {
        var errors = await CheckCustomerAndDatesAsync(request.CustomerId, request.StartDate, request.EndDate, ct);
        if (errors.Count > 0)
        {
            throw new ApiRuleException(StatusCodes.Status400BadRequest, "invalid_contract",
                "The draft contains invalid data.", errors);
        }
    }

    private async Task<Dictionary<string, string[]>> CheckCustomerAndDatesAsync(
        Guid customerId, DateOnly start, DateOnly end, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var customer = await repository.LockCustomerForShareAsync(customerId, ct);
        if (customer is not { Status: CustomerStatus.Active })
        {
            errors["customerId"] = ["Select an existing active customer."];
        }
        if (start == default || end == default || start > end)
        {
            errors["effectiveDates"] = ["Both dates are required and the start date must be on or before the end date."];
        }
        return errors;
    }

    private static void ApplyDraft(Contract contract, SaveContractRequest request)
    {
        contract.CustomerId = request.CustomerId;
        contract.StartDate = request.StartDate;
        contract.EndDate = request.EndDate;
        contract.SubmissionContent = string.IsNullOrWhiteSpace(request.SubmissionContent)
            ? null
            : request.SubmissionContent.Trim();
    }

    private static ContractResponse ToResponse(Contract contract) =>
        new(contract.Id, contract.ContractNo, contract.CustomerId, contract.StartDate, contract.EndDate,
            contract.Status.ToString(), contract.SubmissionContent, contract.SubmittedAt);
}
