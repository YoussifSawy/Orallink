using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oralink.DTOs;
using Oralink.DTOs.Auth;
using Oralink.Models;
using Oralink.Services;
using System.Net.Mail;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace Oralink.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly JwtService _jwtService;
        private readonly ILogger<AuthController> _logger;
        private readonly AppDbContext _db;
        private readonly IEmailService _emailService;

        public AuthController(
            IUserService userService,
            JwtService jwtService,
            ILogger<AuthController> logger,
            AppDbContext db,
            IEmailService emailService)
        {
            _userService = userService;
            _jwtService = jwtService;
            _logger = logger;
            _db = db;
            _emailService = emailService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDTO request)
        {
            if (string.IsNullOrWhiteSpace(request.Email)
                || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Email and password are required");

            var user = await _userService.AuthenticateUser(request.Email, request.Password);

            if (user == null)
                return Unauthorized(new
                {
                    Success = false,
                    Message = "Invalid email or password"
                });

            if (user.Role == "Student" &&
                !Regex.IsMatch(user.Email, @"@o6u\.edu\.eg$", RegexOptions.IgnoreCase))
                return Unauthorized(new
                {
                    Success = false,
                    Message = "Students must use O6U email"
                });

            var token = _jwtService.GenerateToken(user);

            return Ok(new
            {
                success = true,
                token,
                user = new
                {
                    user.Id,
                    user.Name,
                    user.Email,
                    user.Role
                }
            });
        }

        [HttpGet("me")]
        [Authorize]
        public IActionResult GetCurrentUser()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            var nameClaim = User.FindFirst(ClaimTypes.Name);
            var emailClaim = User.FindFirst(ClaimTypes.Email);
            var roleClaim = User.FindFirst(ClaimTypes.Role);

            if (idClaim == null || nameClaim == null
                || emailClaim == null || roleClaim == null)
                return Unauthorized(new { Message = "Invalid token" });

            return Ok(new CurrentUserDto
            {
                Id = int.Parse(idClaim.Value),
                Name = nameClaim.Value,
                Email = emailClaim.Value,
                Role = roleClaim.Value
            });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
        {
            var email = dto.Email.Trim().ToLower();

            var user = await _userService.GetUserByEmail(email);
            if (user == null)
                return Ok(new { Message = "If this email exists, an OTP has been sent." });


            var recentOtp = await _db.PasswordResetOtps
                .Where(o => o.Email == email && !o.IsUsed)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (recentOtp != null &&
                recentOtp.CreatedAt > DateTime.UtcNow.AddMinutes(-1))
                return BadRequest(new
                {
                    Message = "Please wait 1 minute before requesting a new OTP."
                });

            var oldOtps = await _db.PasswordResetOtps
                .Where(o => o.Email == email && !o.IsUsed)
                .ToListAsync();

            foreach (var old in oldOtps)
                old.IsUsed = true;


            var otp = GenerateSecureOtp();
            var otpHash = HashOtp(otp);

            _db.PasswordResetOtps.Add(new PasswordResetOtp
            {
                Email = email,
                OtpHash = otpHash,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                IsUsed = false,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();

            try { await _emailService.SendOtpEmailAsync(email, otp); }
            catch (SmtpException ex) { }

            return Ok(new { Message = "If this email exists, an OTP has been sent." });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
        {
            var email = dto.Email.Trim().ToLower();

            var otpRecord = await _db.PasswordResetOtps
                .Where(o => o.Email == email
                         && !o.IsUsed
                         && o.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (otpRecord == null)
                return BadRequest(new { Message = "Invalid or expired OTP." });

            var otpHash = HashOtp(dto.Otp);
            if (otpRecord.OtpHash != otpHash)
                return BadRequest(new { Message = "Invalid OTP." });

            otpRecord.IsUsed = true;

            var user = await _userService.GetUserByEmail(email);
            if (user == null)
                return NotFound(new { Message = "User not found." });

            var hasher = new PasswordHasher<User>();
            user.HashPassword = hasher.HashPassword(user, dto.NewPassword);

            await _db.SaveChangesAsync();

            return Ok(new { Message = "Password reset successfully." });
        }

        private static string GenerateSecureOtp()
        {
            var bytes = new byte[4];
            System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
            var number = Math.Abs(BitConverter.ToInt32(bytes, 0)) % 900000 + 100000;
            return number.ToString();
        }

        private static string HashOtp(string otp)
        {
            var bytes = System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(otp));
            return Convert.ToHexString(bytes);
        }
    }
}