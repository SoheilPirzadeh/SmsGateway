using System.ComponentModel.DataAnnotations;

namespace SmsGatewayCore.Models;

public class Message
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [StringLength(50)]
    public Guid CustomerId { get; set; } // ارجاع به مشتری

    [Required]
    [StringLength(700)] // پشتیبانی از پیام‌های تک‌صفحه‌ای فارسی/انگلیسی
    public string Content { get; set; } = string.Empty;

    [Required]
    [Phone]
    public string Recipient { get; set; } = string.Empty; // شماره گیرنده

    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    [EnumDataType(typeof(MessageStatus))]
    public MessageStatus Status { get; set; } = MessageStatus.Pending;
}
