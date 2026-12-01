using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;
public class ForumReply
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public ForumPost? Post { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    // Replies are one level deep: a reply to a reply is attached to the top-level reply.
    public int? ParentReplyId { get; set; }
    public ForumReply? ParentReply { get; set; }
    [Required, StringLength(1500)] public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
