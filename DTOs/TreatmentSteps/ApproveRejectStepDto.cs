
using System.ComponentModel.DataAnnotations;

namespace Oralink.DTOs.TreatmentSteps
{
    public class ApproveRejectStepDto
    {
      
        [Required]
        [RegularExpression("^(approved|rejected)$",
            ErrorMessage = "Status must be 'approved' or 'rejected'")]
        public string Status { get; set; }

       
        public string? RejectionReason { get; set; }
    }
}