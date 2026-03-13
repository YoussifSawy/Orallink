namespace Oralink.DTOs.Dashboard
{
    public class AllFilesDto
    {
        public int StudentId { get; set; }
        public int FileId { get; set; }
        public string StudentName { get; set; }
        public string PatientName { get; set; }
        public string SubmittedDate { get; set; }   // formatted date
        public string CreationDate { get; set; }   // 👈 نخليه string عشان نتحكم في الفورمات

        public double? Grade { get; set; }
        public string? Feedback { get; set; }

    }
}
