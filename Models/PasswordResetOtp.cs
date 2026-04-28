
using System.ComponentModel.DataAnnotations;

namespace Oralink.Models
{
    public class PasswordResetOtp
    {
        [Key]
        public int Id { get; set; }

        public string Email { get; set; }

        public string OtpHash { get; set; }

        public DateTime ExpiresAt { get; set; }

        public bool IsUsed { get; set; } = false;

       
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}