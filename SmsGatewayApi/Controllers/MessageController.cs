using Microsoft.AspNetCore.Mvc;
using SmsGatewayCore.Exceptions;
using SmsGatewayCore.Models;
using SmsGatewayService.Services;
using System.ComponentModel.DataAnnotations;

namespace SmsGatewayApi.Controllers
{
    [ApiController]
    [Route("api/messages")]
    public class MessageController : ControllerBase
    {
        private readonly IMessageService _messageService;

        public MessageController(IMessageService messageService)
            => _messageService = messageService;

        [HttpPost]
        [ProducesResponseType(typeof(SendMessageResponse), 202)]
        [ProducesResponseType(403)]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageRequest request)
        {
            try
            {
                var response = await _messageService.SendMessageAsync(request);
                return Accepted(response);
            }
            catch (InsufficientBalanceException)
            {
                return StatusCode(403, "موجودی کافی نیست");
            }
        }

        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyCollection<Message>), 200)]
        public async Task<IActionResult> GetMessages(
            [FromRoute] Guid customerId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            var result = await _messageService.GetMessagesAsync(customerId, page, pageSize);
            return Ok(result);
        }
    }
}
