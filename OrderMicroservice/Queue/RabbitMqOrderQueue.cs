using System.Text.Json;
using Microsoft.Extensions.Options;
using OrderMicroservice.Dtos;
using OrderMicroservice.Options;
using RabbitMQ.Client;

namespace OrderMicroservice;

public class RabbitMqOrderQueue(IRabbitMqProvider provider, IOptions<RabbitMqOptions> options)
    : IOrderQueue
{
    private readonly RabbitMqOptions _o = options.Value;

    public async Task EnqueueAsync(Guid orderId, CancellationToken ct)
    {
        var conn = await provider.GetConnectionAsync(ct);
        await using var ch = await conn.CreateChannelAsync(cancellationToken: ct);

        await ch.QueueDeclareAsync(
            queue: _o.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: ct);

        var body = JsonSerializer.SerializeToUtf8Bytes(new OrderQueuedMessage(orderId));

        var props = new BasicProperties { DeliveryMode = DeliveryModes.Persistent };

        await ch.BasicPublishAsync(
            exchange: "",
            routingKey: _o.QueueName,
            mandatory: false,
            basicProperties: props,
            body: body,
            cancellationToken: ct);
    }
}