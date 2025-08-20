namespace SmsGatewayService.Services;

public interface IOperatorService
{
    Task<bool> DeliverAsync(string recipient, string content, CancellationToken ct);
}
