using System.ComponentModel.DataAnnotations;

namespace Oralink.DTOs
{
    public class UpdatePatientFileDto
    {
        [Required]
        [StringLength(100)]
        public string PatientName { get; set; }

        [Required]
        public string Gender { get; set; }
        public string MaritalStatus { get; set; }
        public DateOnly BirthDate { get; set; }
        public string Occupation { get; set; }
        public string Address { get; set; }

        [Phone]
        public string ?Phone { get; set; }

        public string ?Department { get; set; }
        public string ?PhysicianName { get; set; }
        public string ?PhysicianPhone { get; set; }
        public DateOnly? LastVisit { get; set; }

        public string ?ReasonForVisit { get; set; }
        public string ?ChiefComplaint { get; set; }

        public string ?Onset { get; set; }
        public string ?Course { get; set; }
        public string ?Severity { get; set; }
        public string ?Distribution { get; set; }
        public string ?PrecipitatingFactors { get; set; }
        public string ?RelievingFactors { get; set; }
        public string ?LocationAndRadiation { get; set; }
        public string ?AssociatedSymptoms { get; set; }
        public string ?PreviousTreatment { get; set; }

        public List<IFormFile>? PostPatientImages { get; set; }        // new Pre images to add
        public List<IFormFile>? PrePatientImages { get; set; }       // new Post images to add
        public string? DeletedPreImageUrls { get; set; }   // comma separated URLs
        public string? DeletedPostImageUrls { get; set; }  // comma separated URLs
        public IFormFile? XRay { get; set; }

        public string ?MedicalHistory { get; set; }   // JSON
        public string ?DentalHistory { get; set; }    // JSON
        public string ?DepartmentData { get; set; }   // JSON

   //     public string? TreatmentProcedures { get; set; }
    }
}
