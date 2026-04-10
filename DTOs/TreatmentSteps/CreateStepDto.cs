// DTOs/TreatmentSteps/CreateStepDto.cs
using System.ComponentModel.DataAnnotations;

namespace Oralink.DTOs.TreatmentSteps
{
    public class CreateStepDto
    {
        [Required(ErrorMessage = "Title is required")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Description is required")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Date is required")]
        public DateOnly Date { get; set; }
    }
}