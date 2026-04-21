using System.ComponentModel.DataAnnotations;

namespace Oralink.DTOs.Auth
{
    public class ForgotPasswordDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }
    }
}