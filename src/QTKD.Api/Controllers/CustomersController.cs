using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Contracts;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController(QtkdReadService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomerResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var customers = await service.GetCustomersAsync(cancellationToken);
        return Ok(customers);
    }
}
