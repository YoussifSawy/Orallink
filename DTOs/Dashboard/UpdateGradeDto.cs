using System.ComponentModel.DataAnnotations;
namespace Oralink.DTOs
{
    public class UpdateGradeDto
    {
        [Range(0, 10)]
        public int Grade { get; set; }
        public string? Feedback { get; set; }

    }
}