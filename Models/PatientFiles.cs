using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Oralink.Models
{
    public class PatientFiles
    {
        [Key]
        public long FileId { get; set; }

        [ForeignKey("Student")]
        public int StudentId { get; set; }

        [Required]
        [StringLength(100)]
        public string PatientName { get; set; }

        [Required]
        public string Gender { get; set; }

        public string MaritalStatus { get; set; }

        public DateOnly? BirthDate { get; set; }

        public string Occupation { get; set; }
        public string Address { get; set; }

        [Phone]
        public string Phone { get; set; }

        public string Department { get; set; }
        public string PhysicianName { get; set; }
        public string PhysicianPhone { get; set; }

        public DateOnly? LastVisit { get; set; }
        public string ReasonForVisit { get; set; } 
        public string ChiefComplaint { get; set; }
        public string Onset { get; set; }
        public string Course { get; set; }
        public string Severity { get; set; }
        public string Distribution { get; set; }
        public string PrecipitatingFactors { get; set; }
        public string RelievingFactors { get; set; }
        public string LocationAndRadiation { get; set; }
        public string AssociatedSymptoms { get; set; }
        public string PreviousTreatment { get; set; }

        public ICollection<PatientImages> PatientImages { get; set; }

        public string? XRay { get; set; }            // optional

        public string? DepartmentData { get; set; }   // JSON
        public string? MedicalHistory { get; set; }   // JSON
        public string? DentalHistory { get; set; }    // JSON

        // public string? TreatmentProcedures { get; set; }
        //--------//
        public ICollection<TreatmentStep> TreatmentSteps { get; set; }
     = new List<TreatmentStep>();

        public DateTime CreationDate { get; set; }

        [Range(0, 10)]
        public double? AiGrade { get; set; }

        [Range(0, 10)]
        public double? DoctorGrade { get; set; }

        public string? FeedBack { get; set; }

        public bool IsSubmitted { get; set; }

        public DateTime? SubmittedDate { get; set; }   // new column

        // Navigation property
        public User Student { get; set; }

        public string? GradedBy { get; set; }

        public bool IsLate { get; set; } = false;

    }
}