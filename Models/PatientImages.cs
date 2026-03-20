using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Oralink.Models
{
    public class PatientImages
    {
        [Key]
        public long ImageId { get; set; }

        [ForeignKey("PatientFile")]
        public long FileId { get; set; }

        [Required]
        public string ImageUrl { get; set; }

        [Required]
        public string ImageType { get; set; } // "Pre" or "Post"

        // Navigation property
        public PatientFiles PatientFile { get; set; }
    }
}