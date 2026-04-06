using System.ComponentModel.DataAnnotations;

namespace Oralink.DTOs.Dashboard
{
    public class DeadlineDto
    {
        public bool IsEnabled { get; set; }

        [DisplayFormat(DataFormatString = "yyyy-MM-dd HH:mm:ss")]
        public string? DeadlineDate { get; set; }
    }
}