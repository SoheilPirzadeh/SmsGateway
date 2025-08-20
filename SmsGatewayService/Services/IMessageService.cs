using SmsGatewayCore.Models;

namespace SmsGatewayService.Services;

public interface IMessageService
{
    Task<SendMessageResponse> SendMessageAsync(SendMessageRequest request);
    Task<IReadOnlyCollection<Message>> GetMessagesAsync(Guid customerId, int page = 1, int pageSize = 50);
}
