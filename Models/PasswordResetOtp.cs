// Models/PasswordResetOtp.cs
using System.ComponentModel.DataAnnotations;

namespace Oralink.Models
{
    public class PasswordResetOtp
    {
        [Key]
        public int Id { get; set; }

        public string Email { get; set; }

        // ✅ Stored as HASH not plain text
        public string OtpHash { get; set; }

        public DateTime ExpiresAt { get; set; }

        public bool IsUsed { get; set; } = false;

        // ✅ Rate limiting - track when last OTP was sent
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}