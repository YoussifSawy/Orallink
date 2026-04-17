namespace Oralink.DTOs.Dashboard
{
    public class AllFilesDto
    {
        public int StudentId { get; set; }
        public int FileId { get; set; }
        public string StudentName { get; set; }
        public string PatientName { get; set; }
        public DateTime CreationDate { get; set; }
        public DateTime? SubmittedDate { get; set; }
        public double? Grade { get; set; }
        public string? Feedback { get; set; }
        public bool IsLate { get; set; }


    }
}
