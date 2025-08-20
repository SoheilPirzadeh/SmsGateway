using Microsoft.EntityFrameworkCore;
using SmsGatewayCore.Contextes;
using StackExchange.Redis;

namespace SmsGatewayService.Services;

public class RedisBalanceService : IBalanceService
{
    private readonly IDatabase _redis;
    private readonly MessagingContext _dbContext;

    public RedisBalanceService(IConnectionMultiplexer redis, MessagingContext dbContext)
    {
        _redis = redis.GetDatabase();
        _dbContext = dbContext;
    }

    public async Task<int> GetBalanceAsync(Guid customerId)
    {
        // اولویت خواندن از Redis
        var balance = await _redis.StringGetAsync($"balance:{customerId}");
        if (!string.IsNullOrWhiteSpace(balance)) return int.Parse(balance);

        // در صورت عدم وجود در Redis، از DB بخوان
        var dbBalance = await _dbContext.Customers
            .Where(c => c.Id == customerId)
            .Select(c => c.Balance)
            .FirstOrDefaultAsync();

        // ذخیره در Redis برای درخواست‌های بعدی
        await _redis.StringSetAsync($"balance:{customerId}", dbBalance, TimeSpan.FromMinutes(5));
        return dbBalance;
    }

    public async Task<bool> DeductBalanceAsync(Guid customerId, int amount = 1)
    {
        var redisKey = $"balance:{customerId}";

        // 1. کاهش موجودی در Redis (اتمیک)
        var result = await _redis.StringDecrementAsync(redisKey, amount);
        if (result < 0)
        {
            // 2. در صورت منفی شدن، بازیابی موجودی اصلی از DB
            var dbBalance = await GetBalanceAsync(customerId);
            if (dbBalance < amount)
            {
                // 3. بازگرداندن موجودی در Redis
                await _redis.StringIncrementAsync(redisKey, amount);
                return false;
            }

            // 4. کاهش موجودی در DB
            var affected = await _dbContext.Database.ExecuteSqlRawAsync(
                @"UPDATE Customers 
                  SET Balance = Balance - {0} 
                  WHERE Id = {1} AND Balance >= {0}",
                amount, customerId);

            if (affected == 0) return false;

            // 5. به‌روزرسانی Redis
            await _redis.StringDecrementAsync(redisKey, amount);
            return true;
        }

        return true;
    }
}