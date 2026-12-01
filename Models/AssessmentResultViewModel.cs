namespace TheLearningParadise.Models;
public class AssessmentResultViewModel
{
    public Resource Resource { get; set; } = new();
    public int Score { get; set; }
    public int Total { get; set; }
}
