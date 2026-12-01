namespace TheLearningParadise.Models;
public class LabAttempt
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int VirtualLabId { get; set; }
    public string Code { get; set; } = "";
    public bool Completed { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public User? User { get; set; }
    public VirtualLab? VirtualLab { get; set; }
}
