using System.ComponentModel.DataAnnotations;

namespace Oralink.DTOs.Dashboard
{
    public class DeadlineDto
    {
        public bool IsEnabled { get; set; }
        public string? DeadlineDate { get; set; }
        public bool IsAllowed { get; set; }

    }
}