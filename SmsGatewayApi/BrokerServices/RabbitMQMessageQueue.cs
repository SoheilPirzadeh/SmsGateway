using RabbitMQ.Client;
using SmsGatewayCore.BrokerServices;
using SmsGatewayCore.Models;
using System.Text;
using System.Text.Json;

namespace SmsGatewayApi.BrokerServices;

public class RabbitMQMessageQueue : IMessageQueue, IDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private const string QueueName = "messages";

    public RabbitMQMessageQueue(IConfiguration configuration)
    {
        var factory = new ConnectionFactory
        {
            Uri = new Uri(configuration["RabbitMQ:Uri"] ?? throw new NullReferenceException("RabbitMQ:Uri in Configuration")),
            AutomaticRecoveryEnabled = true, // بازیابی خودکار پس از قطعی اتصال
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
        };

        _connection = factory.CreateConnectionAsync().Result;
        _channel = _connection.CreateChannelAsync().Result;

        // ایجاد صف با قابلیت تعلیق (durable)
        _channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null
        ).Wait();
    }

    public async Task Enqueue(Message message)
    {
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

        await _channel.BasicPublishAsync(
            exchange: "",
            routingKey: QueueName,
            mandatory: true,
            basicProperties: new BasicProperties { Persistent = true },
            body: body
        );
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
