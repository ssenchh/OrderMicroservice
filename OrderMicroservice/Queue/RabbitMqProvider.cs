using Microsoft.Extensions.Options;
using OrderMicroservice.Options;
using RabbitMQ.Client;

namespace OrderMicroservice;

public sealed class RabbitMqProvider(IOptions<RabbitMqOptions> options) : IRabbitMqProvider
{
    private readonly RabbitMqOptions _o = options.Value;
    private IConnection? _conn;

    public async Task<IConnection> GetConnectionAsync(CancellationToken ct)
    {
        if (_conn is not null) return _conn;

        var factory = new ConnectionFactory
        {
            HostName = _o.HostName,
            Port = _o.Port,
            UserName = _o.UserName,
            Password = _o.Password,
            VirtualHost = _o.VirtualHost,
            ClientProvidedName = "orderservice"
        };

        _conn = await factory.CreateConnectionAsync(ct);
        return _conn;
    }

    public async ValueTask DisposeAsync()
    {
        if (_conn is not null)
        {
            await _conn.CloseAsync();
            await _conn.DisposeAsync();
        }
    }
}
