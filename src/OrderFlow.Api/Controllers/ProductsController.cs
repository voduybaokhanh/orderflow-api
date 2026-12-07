using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.Api.Contracts;
using OrderFlow.Api.Domain;
using OrderFlow.Api.Services;

namespace OrderFlow.Api.Controllers;

[ApiController, Route("api/products")]
public class ProductsController(ProductService products) : ControllerBase
{
    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(CreateProductRequest req, CancellationToken ct)
    {
        var created = await products.CreateAsync(req, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<ProductResponse>>> List(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await products.ListAsync(page, pageSize, ct);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> Get(Guid id, CancellationToken ct) =>
        await products.GetAsync(id, ct);
}
