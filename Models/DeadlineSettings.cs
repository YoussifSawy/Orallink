using System.ComponentModel.DataAnnotations;

namespace Oralink.Models
{
    public class DeadlineSettings
    {
        [Key]
        public int Id { get; set; }
        public bool IsEnabled { get; set; }
        public DateTime? DeadlineDate { get; set; }
    }
}