using Oralink.DTOs.TreatmentSteps;

using System.ComponentModel.DataAnnotations;

namespace Oralink.DTOs
{
    public class CreatePatientFileDto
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
        public string? ReasonForVisit { get; set; }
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
        public DateOnly? LastVisit { get; set; }

        [Required]
        [MaxLength(5, ErrorMessage = "You can upload up to 5 Pre images only.")]
        public List<IFormFile> PrePatientImages { get; set; }  // min 1, max 5 — required

        [MaxLength(5, ErrorMessage = "You can upload up to 5 Post images only.")]
        public List<IFormFile>? PostPatientImages { get; set; } // optional at create, max 5
        public IFormFile? XRay { get; set; }


        public string ?DepartmentData { get; set; }  // JSON
        public string ?MedicalHistory { get; set; }  // JSON
        public string ?DentalHistory { get; set; }   // JSON
    // public string? TreatmentProcedures { get; set; }
     //------//

        [Required(ErrorMessage = "Treatment step is required")]
        public CreateStepDto TreatmentStep { get; set; }





        //----//
        public bool? IsSubmitted { get; set; }       // حالة إرسال الملف
    }
}
