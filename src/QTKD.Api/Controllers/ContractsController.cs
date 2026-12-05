using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Auth;
using QTKD.Api.Contracts;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/contracts")]
public sealed class ContractsController(ContractService service) : ControllerBase
{
    [HttpGet("{id}")]
    [ProducesResponseType<ContractResponse>(200)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<ContractResponse>> GetById(Guid id, CancellationToken ct)
    {
        var contract = await service.GetAsync(id, ct);
        return contract is null ? NotFound() : Ok(contract);
    }

    [HttpPost]
    [ProducesResponseType<ContractResponse>(201)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<ContractResponse>> Create(SaveContractRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    [ProducesResponseType<ContractResponse>(200)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<ContractResponse>> Update(Guid id, SaveContractRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, request, ct));

    [Authorize(AuthenticationSchemes = SalesTokenHandler.SchemeName)]
    [HttpPost("{id}/submit")]
    [ProducesResponseType<ContractResponse>(200)]
    [ProducesResponseType<ValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(401)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ValidationProblemDetails>(422)]
    public async Task<ActionResult<ContractResponse>> Submit(Guid id, CancellationToken ct) =>
        Ok(await service.SubmitAsync(id, ct));
}
