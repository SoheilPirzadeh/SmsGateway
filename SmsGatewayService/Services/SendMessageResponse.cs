namespace SmsGatewayService.Services;

public record SendMessageResponse(
    Guid MessageId,
    DateTime EstimatedDelivery
);
