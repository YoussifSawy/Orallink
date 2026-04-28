using System.ComponentModel.DataAnnotations;

namespace Oralink.Models
{
    public class ArchivedFile
    {
        [Key]
        public long Id { get; set; }

        
        public int StudentId { get; set; }
        public string StudentName { get; set; }
        public string StudentEmail { get; set; }

        public long OriginalFileId { get; set; }
        public string PatientName { get; set; }
        public string? Gender { get; set; }
        public string? MaritalStatus { get; set; }
        public DateTime? BirthDate { get; set; }
        public string? Occupation { get; set; }
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Department { get; set; }
        public string? PhysicianName { get; set; }
        public string? PhysicianPhone { get; set; }
        public string? ReasonForVisit { get; set; }
        public string? ChiefComplaint { get; set; }
        public string? Onset { get; set; }
        public string? Course { get; set; }
        public string? Severity { get; set; }
        public string? Distribution { get; set; }
        public string? PrecipitatingFactors { get; set; }
        public string? RelievingFactors { get; set; }
        public string? LocationAndRadiation { get; set; }
        public string? AssociatedSymptoms { get; set; }
        public string? PreviousTreatment { get; set; }
        public string? DepartmentData { get; set; }
        public string? MedicalHistory { get; set; }
        public string? DentalHistory { get; set; }
        public string? XRay { get; set; }
        public string? PrePatientImages { get; set; }
        public string? PostPatientImages { get; set; } 
        public double? AiGrade { get; set; }
        public double? DoctorGrade { get; set; }
        public string? FeedBack { get; set; }
        public string? GradedBy { get; set; }
        public bool IsSubmitted { get; set; }
        public bool IsLate { get; set; }

        public DateTime CreationDate { get; set; }
        public DateTime? SubmittedDate { get; set; }
        public DateTime ArchivedAt { get; set; } = DateTime.UtcNow; }
}