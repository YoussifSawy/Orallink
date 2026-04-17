using System.ComponentModel.DataAnnotations;

namespace Oralink.DTOs.Dashboard
{
    public class GiveGradeDto
    {
        [Range(0, 10)]
        public double Grade { get; set; }
        public string? Feedback { get; set; }


    }
}
