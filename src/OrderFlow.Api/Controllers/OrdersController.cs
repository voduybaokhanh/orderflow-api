using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.Api.Auth;
using OrderFlow.Api.Contracts;
using OrderFlow.Api.Services;

namespace OrderFlow.Api.Controllers;

[ApiController, Route("api/orders"), Authorize]
public class OrdersController(OrderService orders) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest req, CancellationToken ct)
    {
        var created = await orders.CreateAsync(User.GetUserId(), req, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> ListMine(CancellationToken ct) =>
        Ok(await orders.ListMineAsync(User.GetUserId(), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponse>> Get(Guid id, CancellationToken ct) =>
        await orders.GetAsync(id, User.GetUserId(), User.IsAdmin(), ct);

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<OrderResponse>> Cancel(Guid id, CancellationToken ct) =>
        await orders.CancelAsync(id, User.GetUserId(), User.IsAdmin(), ct);
}
