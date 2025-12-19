using System.Text.Json;
using Microsoft.Extensions.Options;
using OrderMicroservice.Dtos;
using OrderMicroservice.Options;
using OrderMicroservice.Services.Interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderMicroservice.BackgroundServices;

public class RabbitMqOrderConsumer(
    IServiceProvider sp,
    IRabbitMqProvider provider,
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqOrderConsumer> log)
    : BackgroundService
{
    private readonly RabbitMqOptions _o = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var conn = await provider.GetConnectionAsync(stoppingToken);
        await using var ch = await conn.CreateChannelAsync(cancellationToken: stoppingToken);

        await ch.QueueDeclareAsync(
            queue: _o.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await ch.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(ch);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var msg = JsonSerializer.Deserialize<OrderQueuedMessage>(ea.Body.Span);
                if (msg is null || msg.OrderId == Guid.Empty)
                {
                    await ch.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                    return;
                }

                using var scope = sp.CreateScope();
                var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();

                await orderService.ProcessOrderAsync(msg.OrderId, stoppingToken);

                await ch.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Processing failed, requeueing");
                await ch.BasicNackAsync(ea.DeliveryTag, false, requeue: true, stoppingToken);
            }
        };

        await ch.BasicConsumeAsync(
            queue: _o.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        log.LogInformation("RabbitMQ consumer started on queue {Queue}", _o.QueueName);

        // Keep service alive
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}