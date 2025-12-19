using Microsoft.AspNetCore.Mvc;
using OrderMicroservice.Dtos;
using OrderMicroservice.Exceptions;
using OrderMicroservice.Services.Interfaces;

namespace OrderMicroservice.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController(
    IOrderService orderService,
    ILogger<OrdersController> logger)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] SubmitOrderRequest request,
        string? idempotencyKey,
        CancellationToken ct)
    {
        try
        {
            var result = await orderService.SubmitOrderAsync(request, idempotencyKey, ct);

            return Accepted(new
            {
                OrderId = result.OrderId,
                Status = result.Status,
            });
        }
        catch (IdempotencyConflictException ex)
        {
            return Conflict(new { Error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Invalid order submission");
            return BadRequest(new
            {
                Error = ex.Message
            });
        }
    }

    [HttpGet("{orderId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromRoute] Guid orderId,
        CancellationToken ct)
    {
        var order = await orderService.GetOrderAsync(orderId, ct);
        return order is null ? NotFound() : Ok(order);
    }
}