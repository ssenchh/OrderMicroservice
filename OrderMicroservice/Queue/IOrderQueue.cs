namespace OrderMicroservice;

public interface IOrderQueue
{
    Task EnqueueAsync(Guid orderId, CancellationToken ct);
}