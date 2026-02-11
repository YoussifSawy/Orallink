namespace Oralink.DTOs
{
    public class PatientFileDetailsDto
    {
        public long FileId { get; set; }
        public int StudentId { get; set; }

        public string PatientName { get; set; }
        public string Gender { get; set; }
        public string MaritalStatus { get; set; }
        public DateTime? BirthDate { get; set; }
        public string Occupation { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }

        public string Department { get; set; }
        public string PhysicianName { get; set; }
        public string PhysicianPhone { get; set; }
        public DateTime? LastVisit { get; set; }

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

        public string PrePatientImage { get; set; }
        public string PostPatientImage { get; set; }
        public string XRay { get; set; }

        public string MedicalHistory { get; set; }   // JSON
        public string DentalHistory { get; set; }    // JSON
        public string DepartmentData { get; set; }   // JSON

        public DateTime CreationDate { get; set; }

        public string AiGrade { get; set; }
        public string DoctorGrade { get; set; }
        public string FeedBack { get; set; }

        public bool IsSubmitted { get; set; }
    }
}
