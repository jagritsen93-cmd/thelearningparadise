using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;
// A single row (Id = 1) holding the bank QR and details shown to students at payment time.
public class PaymentSettings
{
    public int Id { get; set; }
    [StringLength(120)] public string? BankName { get; set; }
    [StringLength(120)] public string? AccountName { get; set; }
    [StringLength(60)] public string? AccountNumber { get; set; }
    [StringLength(300)] public string? QrImageUrl { get; set; }
    [StringLength(800)] public string? Instructions { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
