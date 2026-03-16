namespace Oralink.Models
{
    public class ProcedureStep
    {
        public string Title { get; set; }
        public string Desc { get; set; }
        public string Date { get; set; }
        public string Status { get; set; } = "pending";

    }
}
