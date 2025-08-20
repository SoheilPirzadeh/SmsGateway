using Microsoft.AspNetCore.Mvc;
using SmsGatewayService.Services;

namespace SmsGatewayApi.Controllers
{
    [ApiController]
    [Route("api/customers/{customerId}/balance")]
    public class BalanceController : ControllerBase
    {
        private readonly IBalanceService _balanceService;

        public BalanceController(IBalanceService balanceService)
            => _balanceService = balanceService;

        [HttpGet]
        [ProducesResponseType(typeof(BalanceResponse), 200)]
        public async Task<IActionResult> GetBalance(Guid customerId)
        {
            var balance = await _balanceService.GetBalanceAsync(customerId);
            return Ok(new BalanceResponse(balance));
        }
    }

    public record BalanceResponse(int Balance);
}
