namespace Oralink.DTOs.Dashboard
{
    public class FileStatusDto
    {
        public int FileId { get; set; }
        public int StudentId { get; set; }
        public string StudentName { get; set; }
        public string PatientName { get; set; }
        // public DateOnly SubmittedDate { get; set; }   // ✅ DateOnly
        public string SubmittedDate { get; set; }
        public double? Grade { get; set; }
    }
}
