using SmsGatewayCore.Models;

namespace SmsGatewayCore.BrokerServices;

public interface IMessageQueue
{
    Task Enqueue(Message message);
}
