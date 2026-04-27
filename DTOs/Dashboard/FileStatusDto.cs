namespace Oralink.DTOs.Dashboard
{
    public class FileStatusDto
    {
        public int FileId { get; set; }
        public int StudentId { get; set; }
        public string StudentName { get; set; }
        public string PatientName { get; set; }
        // public DateOnly SubmittedDate { get; set; }   // ✅ DateOnly
        public DateTime CreationDate { get; set; }
        public DateTime? SubmittedDate { get; set; }// 👈 نخليه string عشان نتحكم في الفورمات

        public double? Grade { get; set; }

        public bool IsLate { get; set; }
    }
}
