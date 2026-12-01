using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;
public class Notification
{
    public int Id { get; set; }
    [Required] public int UserId { get; set; }
    [Required, StringLength(120)] public string Title { get; set; } = "";
    [Required, StringLength(500)] public string Message { get; set; } = "";
    [StringLength(30)] public string Type { get; set; } = "Info";
    [StringLength(500)] public string? LinkUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public User? User { get; set; }
}
