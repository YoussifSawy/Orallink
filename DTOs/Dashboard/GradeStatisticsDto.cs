namespace Oralink.DTOs.Dashboard
{
    public class GradeStatisticsDto
    {
        public int TotalFiles { get; set; }
        public double PassPercentage { get; set; }
        public double FailPercentage { get; set; }

        public int Count90to100 { get; set; }
        public int Count80to89 { get; set; }
        public int Count70to79 { get; set; }
        public int Count60to69 { get; set; }
        public int Count0to59 { get; set; }
    }
}
