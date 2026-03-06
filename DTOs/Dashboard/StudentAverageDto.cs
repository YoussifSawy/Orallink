namespace Oralink.DTOs.Dashboard
{
    public class StudentAverageDto
    {
        public int StudentId { get; set; }
        public string StudentName { get; set; }
        public int TotalFiles { get; set; }
        public double AverageGrade { get; set; }
    }
}
