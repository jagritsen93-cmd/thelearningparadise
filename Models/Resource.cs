using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;
public class Resource
{
    public int Id { get; set; }
    [Required, StringLength(120, MinimumLength=3)] public string Title { get; set; } = "";
    [Required, StringLength(60, MinimumLength=2)] public string Category { get; set; } = "";
    [Required, StringLength(500, MinimumLength=10)] public string Description { get; set; } = "";
    [Required, StringLength(10000, MinimumLength=30)] public string Content { get; set; } = "";
    [Required] public string ResourceType { get; set; } = "Lesson";
    [Url, StringLength(500)] public string? MediaUrl { get; set; }
    [StringLength(500)] public string? PdfUrl { get; set; }
    [Url, StringLength(500)] public string? ImageUrl { get; set; }
    [Url, StringLength(500)] public string? AudioUrl { get; set; }
    [Range(1, 600)] public int DurationMinutes { get; set; } = 15;
    [Range(0, 1000000)] public decimal Price { get; set; } = 0;
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
}
