using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oralink.DTOs;
using Oralink.DTOs.Admin;
using Oralink.Services;
using System.Security.Claims;

namespace Oralink.Controllers
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly IUserService _userService;

        public AdminController(IUserService userService)
        {
            _userService = userService;
        }

        // ================= CREATE USER =================

        [HttpPost("create")]
        public async Task<IActionResult> CreateUser(CreateUserDto dto)
        {
            if (dto.Role == "Head of Department")
                return BadRequest(new
                {
                    Message = "Head of Department account already exists and cannot be created again"
                });

            var user = await _userService.CreateUser(
                dto.Name,
                dto.Email,
                dto.Role,
                dto.Password);

            if (user == null)
                return BadRequest(new
                {
                    Message = "Email already exists"
                });

            return Ok(new
            {
                Message = "User created successfully",
                user.Id,
                user.Name,
                user.Email,
                user.Role
            });
        }

        // ================= GET ALL USERS =================

        [HttpGet("get-all-users")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _userService.GetAllUsers();

            return Ok(users);
        }

        // ================= UPDATE USER =================

        [HttpPut("update-user/{id}")]
        public async Task<IActionResult> UpdateUser(int id, UpdateUserDto dto)
        {
            if (dto.Role == "Head of Department")
            {
                return BadRequest(new
                {
                    Message = "Head of Department role cannot be assigned"
                });
            }

            var user = await _userService.UpdateUser(id, new UserUpdateDto
            {
                Name = dto.Name,
                Email = dto.Email,
                Role = dto.Role,
                Password = dto.Password
            });

            if (user == null)
                return NotFound(new { Message = "User not found" });

            return Ok(new
            {
                Message = "User updated successfully",
                user
            });
        }

        // ================= DELETE USER =================

        [HttpDelete("delete-user/{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _userService.GetUserById(id);

            if (user == null)
                return NotFound(new { Message = "User not found" });

            if (user.Role == "Head of Department")
                return BadRequest(new
                {
                    Message = "Head of Department account cannot be deleted"
                });

            var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            if (id == adminId)
                return BadRequest(new { Message = "You cannot delete your own account" });

            var result = await _userService.DeleteUser(id);

            if (!result)
                return NotFound(new { Message = "User not found" });

            return Ok(new { Message = "User deleted successfully" });
        }

        // ================= STATISTICS =================

        [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics()
        {
            var stats = await _userService.GetStatistics();

            return Ok(stats);
        }
        [HttpPut("update-admin-profile")]
        public async Task<IActionResult> UpdateAdminProfile(AdminProfileUpdateDto dto)
        {
            var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var result = await _userService.UpdateAdminProfile(adminId, dto);

            if (result == null)
                return NotFound();

            return Ok(new
            {
                Message = "Profile updated successfully",
                User = result
            });
        }

        // ================= add users from excel =================
        //change//

        [HttpPost("create-users-excel")]
        public async Task<IActionResult> BulkCreateUsers([FromBody] BulkCreateUsersDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (dto.Users == null || !dto.Users.Any())
                return BadRequest(new { Message = "Users list is empty" });

            // ===============================
            // ✅ CHECK DUPLICATE EMAILS IN JSON
            // ===============================

            var duplicateEmailsInRequest = dto.Users
                .GroupBy(u => u.Email.ToLower())
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateEmailsInRequest.Any())
            {
                return BadRequest(new
                {
                    Message = "Duplicate emails found in request",
                    Duplicates = duplicateEmailsInRequest
                });
            }

            var usersCreated = new List<object>();
            var errors = new List<string>();

            if (dto.Role == "Head of Department")
            {
                return BadRequest(new
                {
                    Message = "Head of Department account already exists and cannot be created again"
                });
            }

            foreach (var userItem in dto.Users)
            {
                try
                {
                    var user = await _userService.CreateUser(
                        userItem.Name,
                        userItem.Email.ToLower(), // 🔥 دا مهم
                        dto.Role,
                        userItem.Password
                    );

                    if (user == null)
                    {
                        errors.Add($"Email already exists: {userItem.Email}");
                        continue;
                    }

                    usersCreated.Add(new
                    {
                        user.Id,
                        user.Name,
                        user.Email,
                        user.Role
                    });
                }
                catch (Exception ex)
                {
                    errors.Add($"{userItem.Email}: {ex.Message}");
                }
            }

            return Ok(new
            {
                Message = "Bulk process completed",

                Summary = new
                {
                    TotalCreated = usersCreated.Count,
                    TotalErrors = errors.Count
                },

                CreatedUsers = usersCreated,
                Errors = errors
            });
        }
        //change

    }
}