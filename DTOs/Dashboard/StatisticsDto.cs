namespace Oralink.DTOs.Dashboard
{
    public class StatisticsDto
    {
        public int TotalStudents { get; set; }
        public int TotalSupervisors { get; set; }
        public int TotalFiles { get; set; }
        public int TotalDoctors { get; set; }   // 👈 الجديد


        public int GradedFiles { get; set; }
        public int UngradedFiles { get; set; }
        public double AverageGrade { get; set; }
    }
}