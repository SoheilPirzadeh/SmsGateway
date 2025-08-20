using System.ComponentModel.DataAnnotations;

namespace SmsGatewayService.Services;

public record SendMessageRequest(
    [Required] Guid CustomerId,
    [Required][StringLength(700)] string Content,
    [Required][Phone] string Recipient
);
