using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.Contracts;
using QTKD.Api.Models;

namespace QTKD.Tests.Integration;

[Trait("Category", "Integration")]
public sealed class Week07ApiTests(PostgresApiFixture postgres) : IClassFixture<PostgresApiFixture>, IDisposable
{
    private const string CustomersPath = "/api/customers";
    private const string ContractsPath = "/api/contracts";
    private const string PriceListsPath = "/api/price-lists";
    private const string ServiceScope = "Bốc xếp và lưu kho trong tháng 12.";
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly DateOnly End = new(2026, 12, 31);

    private readonly HttpClient client = postgres.CreateClient();

    [PostgresFact]
    public async Task TC01_CreateCustomer_ReadsSameCustomerFromApiAndPostgres()
    {
        var request = CustomerRequest();
        using var response = await client.PostAsJsonAsync(CustomersPath, request);

        var created = await ReadResponseAsync<CustomerResponse>(response, HttpStatusCode.Created);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(request.CustomerCode, created.CustomerCode);
        Assert.Equal(request.Name, created.Name);
        Assert.Equal("Active", created.Status);
        Assert.Equal($"/api/customers/{created.Id}", response.Headers.Location?.AbsolutePath);

        using var get = await client.GetAsync($"{CustomersPath}/{created.Id}");
        Assert.Equal(created, await ReadResponseAsync<CustomerResponse>(get, HttpStatusCode.OK));
        var persisted = await postgres.QueryAsync(db => db.Customers.SingleAsync(row => row.Id == created.Id));
        Assert.Equal(request.CustomerCode, persisted.CustomerCode);
        Assert.Equal(request.Name, persisted.Name);
        Assert.Equal(request.TaxCode, persisted.TaxCode);
        Assert.Equal(CustomerStatus.Active, persisted.Status);
    }

    [PostgresFact]
    public async Task TC02_CreateCustomerWithoutName_ReturnsValidationErrorAndDoesNotInsert()
    {
        var request = CustomerRequest() with { Name = "" };
        using var response = await client.PostAsJsonAsync(CustomersPath, request);

        var problem = await ReadResponseAsync<JsonElement>(response, HttpStatusCode.BadRequest);
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.Contains(problem.GetProperty("errors").EnumerateObject(),
            field => field.Name.Equals("name", StringComparison.OrdinalIgnoreCase) &&
                     field.Value.EnumerateArray().Any(message => !string.IsNullOrWhiteSpace(message.GetString())));
        Assert.False(await postgres.QueryAsync(db => db.Customers.AnyAsync(row => row.CustomerCode == request.CustomerCode)));
    }

    [PostgresFact]
    public async Task TC03_UpdateDraft_PersistsNewScopeAndKeepsDraft()
    {
        var draft = await CreateDraftAsync();
        var changed = UpdateRequest(draft, "Phạm vi điều chỉnh.");

        using var response = await client.PutAsJsonAsync($"{ContractsPath}/{draft.Id}", changed);
        var updated = await ReadResponseAsync<ContractResponse>(response, HttpStatusCode.OK);

        Assert.Equal(draft.Id, updated.Id);
        Assert.Equal("Draft", updated.Status);
        Assert.Equal(changed.SubmissionContent, updated.SubmissionContent);
        Assert.Null(updated.SubmittedAt);
        await AssertContractMatchesApiAndPostgresAsync(updated);
    }

    [PostgresFact]
    public async Task TC04_UpdatePendingApproval_IsRejectedAndLeavesContractUnchanged()
    {
        var draft = await CreateDraftAsync(ServiceScope);
        using var submit = await SubmitAsync(draft.Id);
        var pending = await ReadResponseAsync<ContractResponse>(submit, HttpStatusCode.OK);
        Assert.Equal("PendingApproval", pending.Status);

        using var response = await client.PutAsJsonAsync(
            $"{ContractsPath}/{draft.Id}", UpdateRequest(draft, "Phạm vi thay đổi."));

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "contract_not_editable");
        await AssertContractMatchesApiAndPostgresAsync(pending);
    }

    [PostgresFact]
    public async Task TC05_SubmitWithoutScope_ReturnsCtr02AndLeavesDraftUnchanged()
    {
        var draft = await CreateDraftAsync();

        using var response = await SubmitAsync(draft.Id);

        var problem = await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "ctr_02_not_met");
        Assert.NotEmpty(problem.GetProperty("errors").GetProperty("submissionContent").EnumerateArray());
        await AssertContractMatchesApiAndPostgresAsync(draft);
    }

    [PostgresFact]
    public async Task TC06_CompleteDraftAfterValidationError_SubmitsAndReadsPendingApproval()
    {
        var draft = await CreateDraftAsync();
        using var firstAttempt = await SubmitAsync(draft.Id);
        await AssertProblemAsync(firstAttempt, HttpStatusCode.UnprocessableEntity, "ctr_02_not_met");
        await AssertContractMatchesApiAndPostgresAsync(draft);

        using var update = await client.PutAsJsonAsync($"{ContractsPath}/{draft.Id}", UpdateRequest(draft, ServiceScope));
        var edited = await ReadResponseAsync<ContractResponse>(update, HttpStatusCode.OK);
        Assert.Equal("Draft", edited.Status);
        Assert.Equal(ServiceScope, edited.SubmissionContent);

        using var response = await SubmitAsync(draft.Id);
        var pending = await ReadResponseAsync<ContractResponse>(response, HttpStatusCode.OK);

        Assert.Equal(draft.Id, pending.Id);
        Assert.Equal(draft.CustomerId, pending.CustomerId);
        Assert.Equal("PendingApproval", pending.Status);
        Assert.Equal(ServiceScope, pending.SubmissionContent);
        Assert.NotNull(pending.SubmittedAt);
        await AssertContractMatchesApiAndPostgresAsync(pending);
    }

    [PostgresFact]
    public async Task TC07_SetDraftDirectlyToApproved_IsRejectedAndLeavesDraftUnchanged()
    {
        var draft = await CreateDraftAsync(ServiceScope);

        using var response = await client.PutAsJsonAsync($"{ContractsPath}/{draft.Id}", new
        {
            draft.ContractNo,
            draft.CustomerId,
            draft.StartDate,
            draft.EndDate,
            draft.SubmissionContent,
            Status = "Approved"
        });

        var problem = await ReadResponseAsync<JsonElement>(response, HttpStatusCode.BadRequest);
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.Contains(problem.GetProperty("errors").EnumerateObject(),
            field => field.Name.Contains("status", StringComparison.OrdinalIgnoreCase));
        await AssertContractMatchesApiAndPostgresAsync(draft);
    }

    [PostgresFact]
    public async Task TC08_RepeatSubmission_RejectsDuplicateAndKeepsFirstTimestamp()
    {
        var draft = await CreateDraftAsync(ServiceScope);
        using var first = await SubmitAsync(draft.Id);
        var pending = await ReadResponseAsync<ContractResponse>(first, HttpStatusCode.OK);
        Assert.NotNull(pending.SubmittedAt);

        using var repeated = await SubmitAsync(draft.Id);

        await AssertProblemAsync(repeated, HttpStatusCode.Conflict, "contract_already_submitted");
        await AssertContractMatchesApiAndPostgresAsync(pending);
        Assert.Equal(1, await postgres.QueryAsync(db => db.Contracts.CountAsync(row => row.ContractNo == draft.ContractNo)));
    }

    [PostgresFact]
    public async Task ConcurrentSubmission_CommitsOneRequestAndRejectsTheOther()
    {
        var draft = await CreateDraftAsync(ServiceScope);

        var responses = await Task.WhenAll(SubmitAsync(draft.Id), SubmitAsync(draft.Id));
        using var first = responses[0];
        using var second = responses[1];

        var accepted = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var rejected = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        var pending = await ReadResponseAsync<ContractResponse>(accepted, HttpStatusCode.OK);
        await AssertProblemAsync(rejected, HttpStatusCode.Conflict, "contract_already_submitted");
        Assert.Equal("PendingApproval", pending.Status);
        Assert.NotNull(pending.SubmittedAt);
        await AssertContractMatchesApiAndPostgresAsync(pending);
    }

    [PostgresFact]
    public async Task SubmitWithoutSalesRole_ReturnsUnauthorizedAndLeavesDraftUnchanged()
    {
        var draft = await CreateDraftAsync(ServiceScope);

        using var response = await client.PostAsync($"{ContractsPath}/{draft.Id}/submit", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertContractMatchesApiAndPostgresAsync(draft);
    }

    [PostgresFact]
    public async Task Pricing_RejectsNegativePriceAndPersistsAValidItemUnderItsList()
    {
        var draft = await CreateDraftAsync(ServiceScope);
        var request = new CreatePriceListRequest(NewCode("BG"), "Bảng giá TH7", draft.Id, Start, End);
        using var createList = await client.PostAsJsonAsync(PriceListsPath, request);
        var list = await ReadResponseAsync<PriceListResponse>(createList, HttpStatusCode.Created);
        Assert.Equal(draft.Id, list.ContractId);
        var itemsPath = $"{PriceListsPath}/{list.Id}/items";

        using var negative = await client.PostAsJsonAsync(itemsPath, new AddPriceItemRequest("BOC-XEP", -100m));
        await AssertProblemAsync(negative, HttpStatusCode.BadRequest, "invalid_unit_price");
        Assert.False(await postgres.QueryAsync(db => db.PriceItems.AnyAsync(row => row.PriceListId == list.Id)));

        using var createItem = await client.PostAsJsonAsync(itemsPath, new AddPriceItemRequest("BOC-XEP", 180000.50m));
        var item = await ReadResponseAsync<PriceItemResponse>(createItem, HttpStatusCode.Created);
        using var get = await client.GetAsync($"{itemsPath}/{item.Id}");
        Assert.Equal(item, await ReadResponseAsync<PriceItemResponse>(get, HttpStatusCode.OK));
        var storedList = await postgres.QueryAsync(db => db.PriceLists.SingleAsync(row => row.Id == list.Id));
        var storedItem = await postgres.QueryAsync(db => db.PriceItems.SingleAsync(row => row.Id == item.Id));
        Assert.Equal(draft.Id, storedList.ContractId);
        Assert.Equal(storedList.Id, storedItem.PriceListId);
        Assert.Equal("BOC-XEP", storedItem.ServiceCode);
        Assert.Equal(180000.50m, storedItem.UnitPrice);
    }

    public void Dispose() => client.Dispose();

    private async Task<ContractResponse> CreateDraftAsync(string? scope = null)
    {
        using var customerResponse = await client.PostAsJsonAsync(CustomersPath, CustomerRequest());
        var customer = await ReadResponseAsync<CustomerResponse>(customerResponse, HttpStatusCode.Created);
        var request = new SaveContractRequest(NewCode("HD"), customer.Id, Start, End, scope);
        using var response = await client.PostAsJsonAsync(ContractsPath, request);
        var draft = await ReadResponseAsync<ContractResponse>(response, HttpStatusCode.Created);
        Assert.NotEqual(Guid.Empty, draft.Id);
        Assert.Equal(request.ContractNo, draft.ContractNo);
        Assert.Equal(customer.Id, draft.CustomerId);
        Assert.Equal("Draft", draft.Status);
        Assert.Equal(scope, draft.SubmissionContent);
        Assert.Null(draft.SubmittedAt);
        return draft;
    }

    private async Task<HttpResponseMessage> SubmitAsync(Guid id)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{ContractsPath}/{id}/submit");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", postgres.SalesToken);
        return await client.SendAsync(request);
    }

    private async Task AssertContractMatchesApiAndPostgresAsync(ContractResponse expected)
    {
        using var get = await client.GetAsync($"{ContractsPath}/{expected.Id}");
        Assert.Equal(expected, await ReadResponseAsync<ContractResponse>(get, HttpStatusCode.OK));
        var stored = await postgres.QueryAsync(db => db.Contracts.SingleAsync(row => row.Id == expected.Id));
        var persisted = new ContractResponse(stored.Id, stored.ContractNo, stored.CustomerId, stored.StartDate,
            stored.EndDate, stored.Status.ToString(), stored.SubmissionContent, stored.SubmittedAt);
        Assert.Equal(expected, persisted);
    }

    private static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var problem = await ReadResponseAsync<JsonElement>(response, status);
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.Equal(code, problem.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        return problem;
    }

    private static async Task<T> ReadResponseAsync<T>(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<T>();
        Assert.NotNull(body);
        return body;
    }

    private static SaveContractRequest UpdateRequest(ContractResponse draft, string content) =>
        new(draft.ContractNo, draft.CustomerId, draft.StartDate, draft.EndDate, content);

    private static CreateCustomerRequest CustomerRequest() => new(NewCode("KH"), "Công ty Minh Phát TH7", "0000000007");

    private static string NewCode(string prefix) => $"{prefix}-TH7-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
}
