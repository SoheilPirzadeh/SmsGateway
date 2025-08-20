using System.ComponentModel.DataAnnotations;

namespace SmsGatewayCore.Models;

public class Customer
{
    [Key]
    public Guid Id { get; set; } // شناسه منحصربه‌فرد مشتری (مثلاً API Key)

    public int Balance { get; set; } // موجودی اعتبار
}