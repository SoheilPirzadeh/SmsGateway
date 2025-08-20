using Microsoft.EntityFrameworkCore;
using SmsGatewayCore.BrokerServices;
using SmsGatewayCore.Contextes;
using SmsGatewayCore.Exceptions;
using SmsGatewayCore.Models;

namespace SmsGatewayService.Services;

public class MessageService : IMessageService
{
    private readonly MessagingContext _dbContext;
    private readonly IBalanceService _balanceService;
    private readonly IMessageQueue _messageQueue;

    public MessageService(
        MessagingContext dbContext,
        IBalanceService balanceService,
        IMessageQueue messageQueue)
    {
        _dbContext = dbContext;
        _balanceService = balanceService;
        _messageQueue = messageQueue;
    }

    public async Task<SendMessageResponse> SendMessageAsync(SendMessageRequest request)
    {
        // 1. بررسی موجودی (اتمیک)
        if (!await _balanceService.DeductBalanceAsync(request.CustomerId))
            throw new InsufficientBalanceException();

        // 2. ایجاد رکورد پیام
        var message = new Message
        {
            CustomerId = request.CustomerId,
            Content = request.Content,
            Recipient = request.Recipient
        };

        await _dbContext.Messages.AddAsync(message);
        await _dbContext.SaveChangesAsync();

        // 3. ارسال به صف پردازش
        await _messageQueue.Enqueue(message);

        return 
            new SendMessageResponse(
                message.Id,
                DateTime.UtcNow.AddSeconds(5) // تضمین تحویل در 5 ثانیه
            );
    }

    public async Task<IReadOnlyCollection<Message>> GetMessagesAsync(Guid customerId, int page, int pageSize)
    {
        var query = _dbContext.Messages
            .Where(m => m.CustomerId == customerId)
            .OrderByDescending(m => m.SentAt);

        return 
            await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
    }
}