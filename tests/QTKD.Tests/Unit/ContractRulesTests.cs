using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Moq;
using QTKD.Api.Contracts;
using QTKD.Api.Errors;
using QTKD.Api.Models;
using QTKD.Api.Repositories;
using QTKD.Api.Services;

namespace QTKD.Tests.Unit;

[Trait("Category", "Unit")]
public sealed class ContractRulesTests
{
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly DateOnly End = new(2026, 12, 31);
    private static readonly DateTimeOffset SubmissionTime = new(2026, 12, 12, 8, 0, 0, TimeSpan.Zero);
    private const string ServiceScope = "Bốc xếp và lưu kho.";

    private readonly Mock<IQtkdRepository> repository = new(MockBehavior.Strict);
    private readonly Customer customer = new()
    {
        Id = Guid.NewGuid(),
        CustomerCode = "KH-UNIT",
        Name = "Công ty Minh Phát",
        TaxCode = "0000000007"
    };
    private readonly Contract contract;
    private readonly ContractService service;

    public ContractRulesTests()
    {
        contract = new Contract
        {
            Id = Guid.NewGuid(),
            ContractNo = "HD-UNIT",
            CustomerId = customer.Id,
            StartDate = Start,
            EndDate = End,
            SubmissionContent = ServiceScope
        };
        repository.Setup(repo => repo.InTransactionAsync(
                It.IsAny<Func<Task<ContractResponse>>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<Task<ContractResponse>> action, CancellationToken _) => action());
        repository.Setup(repo => repo.LockContractForUpdateAsync(contract.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contract);
        repository.Setup(repo => repo.LockCustomerForShareAsync(customer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);
        repository.Setup(repo => repo.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        service = new ContractService(repository.Object, new FixedClock());
    }

    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.RevisionRequested)]
    public async Task Ctr01_EditableStatus_AllowsUpdate(ContractStatus status)
    {
        contract.Status = status;
        var request = new SaveContractRequest(contract.ContractNo, customer.Id, Start, End, "Phạm vi đã sửa.");

        var result = await service.UpdateAsync(contract.Id, request, CancellationToken.None);

        Assert.Equal(status.ToString(), result.Status);
        Assert.Equal(request.SubmissionContent, contract.SubmissionContent);
        repository.Verify(repo => repo.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Ctr01_PendingApproval_RejectsUpdateWithoutChangingContract()
    {
        contract.Status = ContractStatus.PendingApproval;
        contract.SubmittedAt = SubmissionTime;
        var request = new SaveContractRequest("HD-UPDATED", customer.Id, Start, End, "Phạm vi đã sửa.");

        var error = await Assert.ThrowsAsync<ApiRuleException>(
            () => service.UpdateAsync(contract.Id, request, CancellationToken.None));

        Assert.Equal(StatusCodes.Status409Conflict, error.StatusCode);
        Assert.Equal("contract_not_editable", error.Code);
        Assert.Equal("HD-UNIT", contract.ContractNo);
        Assert.Equal(ServiceScope, contract.SubmissionContent);
        Assert.Equal(SubmissionTime, contract.SubmittedAt);
        Assert.Equal(ContractStatus.PendingApproval, contract.Status);
        repository.Verify(repo => repo.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Ctr02_And_Ctr03_CompleteDraft_SubmitsToPendingApproval()
    {
        var result = await service.SubmitAsync(contract.Id, CancellationToken.None);

        Assert.Equal("PendingApproval", result.Status);
        Assert.Equal(SubmissionTime, result.SubmittedAt);
        Assert.Equal(ContractStatus.PendingApproval, contract.Status);
        Assert.Equal(SubmissionTime, contract.SubmittedAt);
        repository.Verify(repo => repo.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Ctr02_MissingScope_RejectsSubmitWithoutChangingDraft(string? scope)
    {
        contract.SubmissionContent = scope;

        await AssertDraftRejectedAsync("submissionContent");

        Assert.Equal(scope, contract.SubmissionContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Ctr02_InactiveOrMissingCustomer_RejectsSubmit(bool exists)
    {
        customer.Status = CustomerStatus.Suspended;
        repository.Setup(repo => repo.LockCustomerForShareAsync(customer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exists ? customer : null);

        await AssertDraftRejectedAsync("customerId");
    }

    [Fact]
    public async Task Ctr02_InvalidDates_RejectSubmit()
    {
        contract.StartDate = End.AddDays(1);

        await AssertDraftRejectedAsync("effectiveDates");
    }

    [Fact]
    public void Ctr03_ContractUpdateDto_RejectsAnApprovedStatusInTheJsonRequest()
    {
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var body = JsonSerializer.SerializeToNode(
            new SaveContractRequest(contract.ContractNo, customer.Id, Start, End, ServiceScope), jsonOptions)!.AsObject();
        body["status"] = "Approved";

        var error = Assert.Throws<JsonException>(
            () => JsonSerializer.Deserialize<SaveContractRequest>(body, jsonOptions));

        Assert.Contains("status", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private async Task AssertDraftRejectedAsync(string field)
    {
        var error = await Assert.ThrowsAsync<ApiRuleException>(
            () => service.SubmitAsync(contract.Id, CancellationToken.None));

        Assert.Equal(StatusCodes.Status422UnprocessableEntity, error.StatusCode);
        Assert.Equal("ctr_02_not_met", error.Code);
        Assert.NotNull(error.Errors);
        Assert.NotEmpty(error.Errors[field]);
        Assert.Equal(ContractStatus.Draft, contract.Status);
        Assert.Null(contract.SubmittedAt);
        repository.Verify(repo => repo.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => SubmissionTime;
    }
}
