using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
        private readonly IWebHostEnvironment _env; // ✅ add this
        private readonly AppDbContext _db; // ✅ add this

        public AdminController(IUserService userService, IWebHostEnvironment env, AppDbContext db) // ✅ add this
        {
            _userService = userService;
            _env = env;
            _db = db; // ✅ add this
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
            var existingUser = await _userService.GetUserById(id);
            if (existingUser == null)
                return NotFound(new { Message = "User not found" });

            // Prevent changing role of an existing HOD
            if (existingUser.Role == "Head of Department" && dto.Role != "Head of Department")
            {
                return BadRequest(new
                {
                    Message = "Cannot change role of Head of Department"
                });
            }

            // Prevent assigning HOD role if another HOD exists
            if (dto.Role == "Head of Department" && existingUser.Role != "Head of Department")
            {
                var hodExists = await _userService.GetAllUsers();
                if (hodExists.Any(u => u.Role == "Head of Department"))
                {
                    return BadRequest(new
                    {
                        Message = "There is already a Head of Department account, cannot assign this role"
                    });
                }
            }

            // Apply updates
            var user = await _userService.UpdateUser(id, new UserUpdateDto
            {
                Name = dto.Name,
                Email = dto.Email,
                Role = existingUser.Role == "Head of Department" ? "Head of Department" : dto.Role,
                Password = dto.Password
            });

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
                return BadRequest(new { Message = "Head of Department account cannot be deleted" });

            var adminId = int.Parse(User?.FindFirstValue(ClaimTypes.NameIdentifier));

            if (id == adminId)
                return BadRequest(new { Message = "You cannot delete your own account" });

            // ===== If student, delete their files and images first =====
            if (user.Role == "Student")
            {
                var files = await _db.PatientFiles
                    .Include(f => f.PatientImages)
                    .Where(f => f.StudentId == id)
                    .ToListAsync();

                // Delete images from server
                foreach (var file in files)
                {
                    foreach (var image in file.PatientImages)
                        DeleteImageFromServer(image.ImageUrl);

                    if (!string.IsNullOrEmpty(file.XRay))
                        DeleteImageFromServer(file.XRay);
                }

                // Delete files + images from DB
                _db.PatientFiles.RemoveRange(files);
                await _db.SaveChangesAsync();
            }
            // ===========================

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
                        userItem.Email.ToLower(), 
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
        [HttpDelete("delete-all-students")]
        public async Task<IActionResult> DeleteAllStudents()
        {
            var students = await _userService.GetAllUsers();
            var studentList = students.Where(u => u.Role == "Student").ToList();

            if (!studentList.Any())
                return NotFound(new { Message = "No students found" });

            var studentIds = studentList.Select(s => s.Id).ToList();

            var files = await _db.PatientFiles
                .Include(f => f.PatientImages)
                .Where(f => studentIds.Contains(f.StudentId))
                .ToListAsync();

            var archivedFiles = new List<Oralink.Models.ArchivedFile>();

            foreach (var file in files)
            {
                var student = studentList.FirstOrDefault(s => s.Id == file.StudentId);

                var preUrls = file.PatientImages
                    .Where(i => i.ImageType == "Pre")
                    .Select(i => i.ImageUrl)
                    .ToList();

                var postUrls = file.PatientImages
                    .Where(i => i.ImageType == "Post")
                    .Select(i => i.ImageUrl)
                    .ToList();

                archivedFiles.Add(new Oralink.Models.ArchivedFile
                {
                    OriginalFileId = file.FileId,
                    StudentId = file.StudentId,
                    StudentName = student?.Name ?? "",
                    StudentEmail = student?.Email ?? "",
                    PatientName = file.PatientName,
                    Gender = file.Gender,
                    MaritalStatus = file.MaritalStatus,
                    BirthDate = file.BirthDate.HasValue
                        ? file.BirthDate.Value.ToDateTime(TimeOnly.MinValue)
                        : null,
                    Occupation = file.Occupation,
                    Address = file.Address,
                    Phone = file.Phone,
                    Department = file.Department,
                    PhysicianName = file.PhysicianName,
                    PhysicianPhone = file.PhysicianPhone,
                    ReasonForVisit = file.ReasonForVisit,
                    ChiefComplaint = file.ChiefComplaint,
                    Onset = file.Onset,
                    Course = file.Course,
                    Severity = file.Severity,
                    Distribution = file.Distribution,
                    PrecipitatingFactors = file.PrecipitatingFactors,
                    RelievingFactors = file.RelievingFactors,
                    LocationAndRadiation = file.LocationAndRadiation,
                    AssociatedSymptoms = file.AssociatedSymptoms,
                    PreviousTreatment = file.PreviousTreatment,
                    DepartmentData = file.DepartmentData,
                    MedicalHistory = file.MedicalHistory,
                    DentalHistory = file.DentalHistory,
                    XRay = file.XRay,
                    PrePatientImages = System.Text.Json.JsonSerializer.Serialize(preUrls),
                    PostPatientImages = System.Text.Json.JsonSerializer.Serialize(postUrls),
                    AiGrade = file.AiGrade,
                    DoctorGrade = file.DoctorGrade,
                    FeedBack = file.FeedBack,
                    GradedBy = file.GradedBy,
                    IsSubmitted = file.IsSubmitted,
                    IsLate = file.IsLate,
                    CreationDate = file.CreationDate,
                    SubmittedDate = file.SubmittedDate,
                    ArchivedAt = DateTime.UtcNow
                });
            }

          
            _db.ArchivedFiles.AddRange(archivedFiles);
            await _db.SaveChangesAsync();

            foreach (var file in files)
            {
                foreach (var image in file.PatientImages)
                    DeleteImageFromServer(image.ImageUrl);

                if (!string.IsNullOrEmpty(file.XRay))
                    DeleteImageFromServer(file.XRay);
            }

         
            _db.PatientFiles.RemoveRange(files);
            await _db.SaveChangesAsync();

            foreach (var student in studentList)
                await _userService.DeleteUser(student.Id);

            return Ok(new
            {
                Message = $"{studentList.Count} students deleted and {archivedFiles.Count} files archived successfully."
            });
        }
        // ===== Delete image from server =====
        private void DeleteImageFromServer(string? imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl)) return;

            try
            {
                var fileName = Path.GetFileName(new Uri(imageUrl).LocalPath);
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var fullPath = Path.Combine(webRoot, "Images", fileName);

                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
            }
            catch { }
        }

    }
}
    
