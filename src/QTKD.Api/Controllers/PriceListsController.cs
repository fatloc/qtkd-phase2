using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Contracts;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/price-lists")]
public sealed class PriceListsController(PricingService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PriceListResponse>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetListsAsync(ct));

    [HttpGet("{id}")]
    [ProducesResponseType<PriceListResponse>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<PriceListResponse>> GetById(Guid id, CancellationToken ct) =>
        Ok(await service.GetListAsync(id, ct));

    [HttpPost]
    [ProducesResponseType<PriceListResponse>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<ActionResult<PriceListResponse>> Create(CreatePriceListRequest request, CancellationToken ct)
    {
        var created = await service.CreateListAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("{id}/items")]
    [ProducesResponseType<IReadOnlyList<PriceItemResponse>>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<IReadOnlyList<PriceItemResponse>>> GetItems(Guid id, CancellationToken ct) =>
        Ok(await service.GetItemsAsync(id, ct));

    [HttpGet("{id}/items/{itemId}")]
    [ProducesResponseType<PriceItemResponse>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<PriceItemResponse>> GetItem(Guid id, Guid itemId, CancellationToken ct) =>
        Ok(await service.GetItemAsync(id, itemId, ct));

    [HttpPost("{id}/items")]
    [ProducesResponseType<PriceItemResponse>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<PriceItemResponse>> AddItem(Guid id, AddPriceItemRequest request, CancellationToken ct)
    {
        var created = await service.AddItemAsync(id, request, ct);
        return CreatedAtAction(nameof(GetItem), new { id, itemId = created.Id }, created);
    }
}
