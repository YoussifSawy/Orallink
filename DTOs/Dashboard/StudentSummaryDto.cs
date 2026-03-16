namespace Oralink.DTOs.Dashboard
{
    public class StudentSummaryDto
    {
        public int StudentId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public int SubmittedFilesCount { get; set; }
        public int GradedFilesCount { get; set; }
        public double AverageGrade { get; set; }
    }
}