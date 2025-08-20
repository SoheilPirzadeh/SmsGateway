namespace SmsGatewayCore.Models;

public enum MessageStatus
{
    Pending,   // در صف ارسال
    Delivered, // تحویل به اپراتور
    Failed     // خطا در ارسال
}