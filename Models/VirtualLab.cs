using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;

public class VirtualLab
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Title { get; set; } = "";
    [Required, StringLength(60)] public string Technology { get; set; } = "HTML/CSS/JavaScript";
    [Required, StringLength(500)] public string Description { get; set; } = "";
    [StringLength(12000)] public string StarterCode { get; set; } = "";
    [StringLength(2000)] public string Instructions { get; set; } = "";
    public int EstimatedMinutes { get; set; } = 20;
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
}
