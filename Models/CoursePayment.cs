using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;
public class CoursePayment
{
    public int Id { get; set; }
    [Required] public int UserId { get; set; }
    [Required] public int ResourceId { get; set; }
    [Required, StringLength(40)] public string OrderId { get; set; } = "";
    [Range(0.01, 1000000)] public decimal Amount { get; set; }
    [Required, StringLength(20)] public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
    [StringLength(100)] public string? PaymentReference { get; set; }
    [StringLength(500)] public string? ProofUrl { get; set; }
    [StringLength(500)] public string? AdminNote { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public int? VerifiedById { get; set; }
    public User? User { get; set; }
    public Resource? Resource { get; set; }
}
