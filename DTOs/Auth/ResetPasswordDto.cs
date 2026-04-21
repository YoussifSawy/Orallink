using System.ComponentModel.DataAnnotations;

namespace Oralink.DTOs.Auth
{
    public class ResetPasswordDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [StringLength(6, MinimumLength = 6)]
        public string Otp { get; set; }

        [Required]
        [MinLength(8)]
        public string NewPassword { get; set; }
    }
}