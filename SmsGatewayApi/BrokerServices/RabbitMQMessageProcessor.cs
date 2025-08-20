using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SmsGatewayCore.Contextes;
using SmsGatewayCore.Models;
using SmsGatewayService.Services;
using System.Text;
using System.Text.Json;

namespace SmsGatewayApi.BrokerServices;

public class RabbitMQMessageProcessor : BackgroundService
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly ILogger<RabbitMQMessageProcessor> _logger;
    private readonly IServiceProvider _serviceProvider;
    private const string QueueName = "messages";

    public RabbitMQMessageProcessor(
        IConfiguration configuration,
        ILogger<RabbitMQMessageProcessor> logger,
        IServiceProvider serviceProvider)
    {
        var factory = new ConnectionFactory
        {
            Uri = new Uri(configuration["RabbitMQ:Uri"] ?? throw new NullReferenceException("RabbitMQ:Uri in Configuration")),
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
        };

        _connection = factory.CreateConnectionAsync().Result;
        _channel = _connection.CreateChannelAsync().Result;

        // تنظیم صف با قابلیت تعلیق
        _channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null
        ).Wait();

        // تنظیم تعداد پیام‌های همزمان (برای بهینه‌سازی عملکرد)
        _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 20, global: false).Wait();

        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            try
            {
                await ProcessMessageAsync(ea, stoppingToken);
                await _channel.BasicAckAsync(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message");
                await HandleFailedMessage(ea);
            }
        };

        await _channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false, // تأیید دستی پیام‌ها
            consumer: consumer
        );
    }

    private async Task ProcessMessageAsync(BasicDeliverEventArgs ea, CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MessagingContext>();
        var operatorService = scope.ServiceProvider.GetRequiredService<IOperatorService>();

        var message = JsonSerializer.Deserialize<Message>(
            Encoding.UTF8.GetString(ea.Body.Span)
        ) ?? new Message();

        try
        {
            // ارسال به اپراتور (مثلاً KavehNegar یا Twilio)
            var success = await operatorService.DeliverAsync(
                message.Recipient,
                message.Content,
                ct
            );

            // به‌روزرسانی وضعیت در پایگاه داده
            message.Status = success ? MessageStatus.Delivered : MessageStatus.Failed;
            await dbContext.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Critical error in message processing");
            message.Status = MessageStatus.Failed;
            await dbContext.SaveChangesAsync(ct);
            throw;
        }
    }

    private async Task HandleFailedMessage(BasicDeliverEventArgs ea)
    {
        // سیاست‌های مدیریت خطا:
        // 1. اگر تعداد تلاش‌ها کمتر از 3 باشد: مجدد به صف برگردان
        // 2. در غیر این‌صورت: به صف Dead-Letter منتقل کن

        var retryCount = ea.BasicProperties.Headers?["x-retry-count"] as int? ?? 0;

        if (retryCount < 3)
        {
            var props = new BasicProperties();
            props.Headers = new Dictionary<string, object?> { ["x-retry-count"] = retryCount + 1 };

            await _channel.BasicPublishAsync(
                exchange: "",
                routingKey: QueueName,
                mandatory: true,
                basicProperties: props,
                body: ea.Body
            );

            await _channel.BasicAckAsync(ea.DeliveryTag, false);
        }
        else
        {
            // انتقال به صف Dead-Letter
            await _channel.BasicPublishAsync(
                exchange: "",
                routingKey: "dead-letter-queue",
                mandatory: true,
                basicProperties: new BasicProperties(),
                body: ea.Body
            );

            await _channel.BasicAckAsync(ea.DeliveryTag, false);
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}