// Models/TreatmentStep.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Oralink.Models
{
    public class TreatmentStep
    {
        [Key]
        public long Id { get; set; }

        [ForeignKey("PatientFile")]
        public long FileId { get; set; }

        [Required]
        public string Title { get; set; }

        [Required]
        public string Description { get; set; }

        [Required]
        public DateOnly Date { get; set; }

   
        public string Status { get; set; } = "pending";

     
        public string? RejectionReason { get; set; }

        
        public int? StepNumber { get; set; }


        public string? SupervisorName { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;



        // Navigation
        public PatientFiles PatientFile { get; set; }
    }
}