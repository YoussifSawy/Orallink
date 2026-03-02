using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oralink.DTOs;
using Oralink.DTOs.Admin;
using Oralink.Services;
using System.Security.Claims;
using ClosedXML.Excel;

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


        [HttpPost("upload-users-excel")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadUsersExcel(IFormFile file)
        {
            // ================= VALIDATE FILE =================

            if (file == null || file.Length == 0)
                return BadRequest(new { Message = "Excel file is required" });

            var allowedExtensions = new[] { ".xlsx" };
            var extension = Path.GetExtension(file.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
                return BadRequest(new { Message = "Only .xlsx files are allowed" });

            // ================= PREPARE VALIDATION =================

            var allowedRoles = new[]
            {
              "Student",
              "Doctor",
              "Supervisor",
              "Head of Department"
            };

            var emailValidator = new System.ComponentModel.DataAnnotations.EmailAddressAttribute();

            var usersCreated = new List<object>();
            var errors = new List<string>();

            try
            {
                using var stream = new MemoryStream();
                await file.CopyToAsync(stream);

                using var workbook = new XLWorkbook(stream);

                var worksheet = workbook.Worksheet(1);

                if (worksheet == null)
                    return BadRequest(new { Message = "Excel file is empty" });

                var rows = worksheet.RowsUsed().Skip(1); // skip header row

                // ================= PROCESS EACH ROW =================

                foreach (var row in rows)
                {
                    var rowNumber = row.RowNumber();

                    try
                    {
                        var name = row.Cell(1).GetString().Trim();
                        var email = row.Cell(2).GetString().Trim();
                        var role = row.Cell(3).GetString().Trim();
                        var password = row.Cell(4).GetString().Trim();

                        // ===== Required fields validation =====

                        if (string.IsNullOrWhiteSpace(name))
                        {
                            errors.Add($"Row {rowNumber}: Name is required");
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(email))
                        {
                            errors.Add($"Row {rowNumber}: Email is required");
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(role))
                        {
                            errors.Add($"Row {rowNumber}: Role is required");
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(password))
                        {
                            errors.Add($"Row {rowNumber}: Password is required");
                            continue;
                        }

                        // ===== Password minimum length =====

                        if (password.Length < 8)
                        {
                            errors.Add($"Row {rowNumber}: Password must be at least 8 characters");
                            continue;
                        }

                        // ===== Email validation =====

                        if (!emailValidator.IsValid(email))
                        {
                            errors.Add($"Row {rowNumber}: Invalid email format");
                            continue;
                        }

                        // ===== Role validation =====

                        if (!allowedRoles.Contains(role))
                        {
                            errors.Add($"Row {rowNumber}: Invalid role '{role}'");
                            continue;
                        }

                        // ===== Prevent creating Admin =====

                        if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                        {
                            errors.Add($"Row {rowNumber}: Cannot create Admin user");
                            continue;
                        }

                        // ===== Create user =====

                        var user = await _userService.CreateUser(name, email, role, password);

                        if (user == null)
                        {
                            errors.Add($"Row {rowNumber}: Email already exists ({email})");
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
                        errors.Add($"Row {rowNumber}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Message = "Error processing Excel file",
                    Error = ex.Message
                });
            }

            // ================= RETURN RESULT =================

            return Ok(new
            {
                Message = "Excel processed successfully",

                Summary = new
                {
                    TotalCreated = usersCreated.Count,
                    TotalErrors = errors.Count
                },

                CreatedUsers = usersCreated,

                Errors = errors
            });
        }


    }
}