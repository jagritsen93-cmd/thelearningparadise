namespace TheLearningParadise.Models;
public class AssessmentAttempt
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int ResourceId { get; set; }
    public Resource? Resource { get; set; }
    public int Score { get; set; }
    public int Total { get; set; }
    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
}
