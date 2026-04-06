namespace Oralink.DTOs.Supervisor
{
    public class SupervisorStudentFileDto
    {
        public long FileId { get; set; }
        public string PatientName { get; set; }
        public DateTime CreationDate { get; set; } // ✅ changed from string
    }
}
