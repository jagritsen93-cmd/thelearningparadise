namespace TheLearningParadise.Models;
public class Progress
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int ResourceId { get; set; }
    public Resource? Resource { get; set; }
    public bool Completed { get; set; }
    public int ProgressPercent { get; set; }
    public bool ContentCompleted { get; set; }
    public bool VideoCompleted { get; set; }
    public bool PdfCompleted { get; set; }
    public bool Module1Completed { get; set; }
    public bool Module2Completed { get; set; }
    public bool Module3Completed { get; set; }
    public bool Module4Completed { get; set; }
    public bool Module5Completed { get; set; }
    public DateTime? LastActivityAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
