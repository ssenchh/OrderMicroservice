using RabbitMQ.Client;

namespace OrderMicroservice;

public interface IRabbitMqProvider : IAsyncDisposable
{
    Task<IConnection> GetConnectionAsync(CancellationToken ct);
}