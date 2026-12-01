using System.ComponentModel.DataAnnotations;
namespace TheLearningParadise.Models;
public class AssessmentQuestion
{
    public int Id { get; set; }
    public int ResourceId { get; set; }
    public Resource? Resource { get; set; }
    [Required, StringLength(500)] public string Question { get; set; } = "";
    [Required, StringLength(250)] public string OptionA { get; set; } = "";
    [Required, StringLength(250)] public string OptionB { get; set; } = "";
    [Required, StringLength(250)] public string OptionC { get; set; } = "";
    [Required, StringLength(250)] public string OptionD { get; set; } = "";
    [Required, RegularExpression("[ABCD]")] public string CorrectAnswer { get; set; } = "A";
    [StringLength(500)] public string Explanation { get; set; } = "";
}
