using Microsoft.AspNetCore.Mvc;
using Oralink.Models;
using Oralink.Services;
using System.Runtime.Intrinsics.X86;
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

        public AuthController(
            IUserService userService,
            JwtService jwtService,
            ILogger<AuthController> logger)
        {
            _userService = userService;
            _jwtService = jwtService;
            _logger = logger;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDTO request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest("Email and password are required");
            }

            var user = await _userService.AuthenticateUser(
                request.Email,
                request.Password
            );

            if (user == null)
            {
                return Unauthorized(new
                {
                    Success = false,
                    Message = "Invalid email or password"
                }); 
            }

            if (user.Role == "Student" &&
                !Regex.IsMatch(user.Email, @"@o6u\.edu\.eg$", RegexOptions.IgnoreCase))
            {
                return Unauthorized(new
                {
                    Success = false,
                    Message = "Students must use O6U email"
                });
            }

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
    }
}
