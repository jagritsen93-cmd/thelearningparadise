using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;
public class ForumPost
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    [Required, StringLength(120)] public string Title { get; set; } = "";
    [Required, StringLength(2000)] public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Optional shared resource. These are filled in by the server (never trusted from the form):
    // the link, a human label, the title found at the link, a thumbnail and where it comes from.
    [StringLength(500)] public string? ResourceUrl { get; set; }
    [StringLength(40)] public string? ResourceType { get; set; }
    [StringLength(200)] public string? ResourceTitle { get; set; }
    [StringLength(500)] public string? ResourceThumbnailUrl { get; set; }
    [StringLength(200)] public string? ResourceSource { get; set; }

    public ICollection<ForumReply> Replies { get; set; } = new List<ForumReply>();
}
