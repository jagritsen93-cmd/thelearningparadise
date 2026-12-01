namespace TheLearningParadise.Models;
public class LabWorkspaceViewModel
{
    public VirtualLab Lab { get; set; } = new();
    public string Code { get; set; } = "";
    public bool Completed { get; set; }
}
