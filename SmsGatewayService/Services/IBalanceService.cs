namespace SmsGatewayService.Services;

public interface IBalanceService
{
    Task<int> GetBalanceAsync(Guid customerId);
    Task<bool> DeductBalanceAsync(Guid customerId, int amount = 1);
}
