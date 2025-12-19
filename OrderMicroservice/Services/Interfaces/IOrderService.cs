using OrderMicroservice.Dtos;

namespace OrderMicroservice.Services.Interfaces;

public interface IOrderService
{
    Task<SubmitOrderResult> SubmitOrderAsync(SubmitOrderRequest request, string? idempotencyKey, CancellationToken ct);
    Task ProcessOrderAsync(Guid orderId, CancellationToken ct);
    Task<OrderDto?> GetOrderAsync(Guid orderId, CancellationToken ct);
}