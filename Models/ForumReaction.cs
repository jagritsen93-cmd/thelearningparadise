using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;
// One like (+1) or dislike (-1) per user per post/reply.
public class ForumReaction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    [Required, StringLength(10)] public string TargetType { get; set; } = "Post"; // "Post" or "Reply"
    public int TargetId { get; set; }
    public int Value { get; set; }                                             // 1 = like, -1 = dislike
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
