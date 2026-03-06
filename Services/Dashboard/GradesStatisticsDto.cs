namespace Oralink.Services
{
    public class GradesStatisticsDto
    {
        public double SuccessPercentage { get; set; }
        public double FailPercentage { get; set; }
        public int Grade90_100 { get; set; }
        public int Grade80_89 { get; set; }
        public int Grade70_79 { get; set; }
        public int Grade60_69 { get; set; }
        public int Grade0_59 { get; set; }
    }
}