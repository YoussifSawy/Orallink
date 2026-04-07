// Models/Notification.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Oralink.Models
{
    public class Notification
    {
        [Key]
        public long Id { get; set; }

        
        [ForeignKey("Student")]
        public int StudentId { get; set; }

        public string Title { get; set; }

        public string Description { get; set; }

        public string Type { get; set; }

  
        public long? RelatedFileId { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        
        public User Student { get; set; }
    }
}