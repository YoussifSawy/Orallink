using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oralink.DTOs;
using Oralink.Models;
using Oralink.Services;
using System.Security.Claims;
namespace Oralink.Controllers
{
    [ApiController]
    [Route("api/patient-files")]
    [Authorize(Roles = "Student")]
    public class PatientFilesController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;
        private readonly IPatientFileService _service;

        public PatientFilesController(IPatientFileService service, IWebHostEnvironment env)
        {
            _service = service;
            _env = env;
        }
        // ========================= CREATE =========================
        [HttpPost("create-patient-file")]
        public async Task<IActionResult> Create([FromForm] CreatePatientFileDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var studentId))
                return Unauthorized(new { Message = "Invalid token" });

            var existingFile = await _service.GetByStudentAndPatientName(studentId, dto.PatientName);
            if (existingFile != null)
                return BadRequest(new { Message = "A file already exists and is not submitted yet." });

            // ✅ Save images directly from DTO
            var preImageUrl = await SaveImage(dto.PrePatientImage);
            if (string.IsNullOrEmpty(preImageUrl))
                return BadRequest(new { Message = "PrePatientImage is required." });
            var postImageUrl = await SaveImage(dto.PostPatientImage);
            var xRayUrl = await SaveImage(dto.XRay);

            var patientFile = new PatientFiles
            {
                StudentId = studentId,
                PatientName = dto.PatientName,
                Gender = dto.Gender,
                MaritalStatus = dto.MaritalStatus,
                BirthDate = dto.BirthDate,
                Occupation = dto.Occupation,
                Address = dto.Address,
                Phone = dto.Phone,
                Department = dto.Department,
                PhysicianName = dto.PhysicianName ?? "",        // ← add ?? ""
                PhysicianPhone = dto.PhysicianPhone ?? "",      // ← add ?? ""
                ReasonForVisit = dto.ReasonForVisit ?? "",
                ChiefComplaint = dto.ChiefComplaint ?? "",
                Onset = dto.Onset ?? "",
                Course = dto.Course ?? "",
                Severity = dto.Severity ?? "",
                Distribution = dto.Distribution ?? "",
                PrecipitatingFactors = dto.PrecipitatingFactors ?? "",
                RelievingFactors = dto.RelievingFactors ?? "",
                LocationAndRadiation = dto.LocationAndRadiation ?? "",
                AssociatedSymptoms = dto.AssociatedSymptoms ?? "",
                PreviousTreatment = dto.PreviousTreatment ?? "",

                PrePatientImage = preImageUrl,
                PostPatientImage = postImageUrl ?? null,
                XRay = xRayUrl ?? null,

                DepartmentData = dto.DepartmentData,
                MedicalHistory = dto.MedicalHistory,
                DentalHistory = dto.DentalHistory,
                TreatmentProcedures = dto.TreatmentProcedures ?? "",

                CreationDate = DateTime.UtcNow,
                IsSubmitted = false
            };

            var fileId = await _service.Create(studentId, patientFile);

            return Ok(new
            {
                Message = "Patient file created successfully",
                FileId = fileId,
                StudentId = patientFile.StudentId,
                PatientName = patientFile.PatientName,
                CreationDate = patientFile.CreationDate.ToString("yyyy-MM-dd HH:mm:ss") // only date + time
            });
        }


        // ========================= UPDATE =========================
        [HttpPut("{fileId:long}/update")]
        public async Task<IActionResult> Update(long fileId, [FromForm] UpdatePatientFileDto dto)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var studentId))
                return Unauthorized(new { Message = "Invalid token" });

            if (!ModelState.IsValid)
                return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

            // ✅ 1️⃣ Get existing file from DB
            var existingFile = await _service.GetById(fileId, studentId);
            if (existingFile == null)
                return NotFound(new { Message = "File not found or not allowed" });

            // ✅ 2️⃣ Save new images if uploaded
            var preImageUrl = await SaveImage(dto.PrePatientImage);
            var postImageUrl = await SaveImage(dto.PostPatientImage);
            var xRayUrl = await SaveImage(dto.XRay);

            // 2️⃣ Delete old images only if a new one was uploaded
           
            if (!string.IsNullOrEmpty(postImageUrl) && !string.IsNullOrEmpty(existingFile.PostPatientImage))
                DeleteImage(existingFile.PostPatientImage);

            if (!string.IsNullOrEmpty(xRayUrl) && !string.IsNullOrEmpty(existingFile.XRay))
                DeleteImage(existingFile.XRay);

            // 2️⃣ User left the field empty (no file uploaded) → delete old and leave null
            if (dto.PostPatientImage == null && !string.IsNullOrEmpty(existingFile.PostPatientImage))
            {
                DeleteImage(existingFile.PostPatientImage);
                postImageUrl = null;  // field will be null in DB
            }
            // 2️⃣ User left the field empty → delete old and leave null
            if (dto.XRay == null && !string.IsNullOrEmpty(existingFile.XRay))
            {
                DeleteImage(existingFile.XRay);
                xRayUrl = null; // field will be null in DB
            }

            var patientFile = new PatientFiles
            {
                FileId = fileId,
                StudentId = studentId,

                PatientName = dto.PatientName,
                Gender = dto.Gender,
                MaritalStatus = dto.MaritalStatus,
                BirthDate = dto.BirthDate,
                Occupation = dto.Occupation,
                Address = dto.Address,
                Phone = dto.Phone,
                Department = dto.Department,
                PhysicianName = dto.PhysicianName ?? "",        // ← add ?? ""
                PhysicianPhone = dto.PhysicianPhone ?? "",      // ← add ?? ""
                ReasonForVisit = dto.ReasonForVisit ?? "",
                ChiefComplaint = dto.ChiefComplaint ?? "",
                Onset = dto.Onset ?? "",
                Course = dto.Course ?? "",
                Severity = dto.Severity ?? "",
                Distribution = dto.Distribution ?? "",
                PrecipitatingFactors = dto.PrecipitatingFactors ?? "",
                RelievingFactors = dto.RelievingFactors ?? "",
                LocationAndRadiation = dto.LocationAndRadiation ?? "",
                AssociatedSymptoms = dto.AssociatedSymptoms ?? "",
                PreviousTreatment = dto.PreviousTreatment ?? "",

                // ✅ If new image uploaded use it, otherwise keep old one
                PrePatientImage = existingFile.PrePatientImage,      // keep PrePatientImage untouched
                PostPatientImage = postImageUrl,                    // updated logic
                XRay = xRayUrl,                                     // updated logic

                DepartmentData = dto.DepartmentData,
                MedicalHistory = dto.MedicalHistory,
                DentalHistory = dto.DentalHistory,
                TreatmentProcedures = dto.TreatmentProcedures

            };

            var updated = await _service.Update(fileId, studentId, patientFile);

            if (!updated)
                return NotFound(new { Message = "Patient file not found or not allowed" });

            return Ok(new { Message = "Patient file updated successfully" });
        }
        // ========================= DELETE IMAGE =========================
        private void DeleteImage(string? imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl))
                return;

            try
            {
                var fileName = Path.GetFileName(new Uri(imageUrl).LocalPath);
                var fullPath = Path.Combine(
                    _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "wwwroot"),
                    "Images",
                    fileName
                );

                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
            }
            catch
            {
                // optional: log error
            }
        }

        // ========================= GET MY FILES =========================
        [HttpGet("my-files")]
        public async Task<IActionResult> GetMyFiles()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var studentId))
                return Unauthorized(new { Message = "Invalid token" });

            var files = await _service.GetByStudentId(studentId);
            return Ok(files);
        }

        // ========================= GET BY ID =========================
        [HttpGet("{fileId:long}/get-by-id")]
        [Authorize(Roles = "Student,Supervisor")]
        public async Task<IActionResult> GetById(long fileId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Unauthorized(new { Message = "Invalid token" });

            var file = await _service.GetById(fileId, userId);

            if (file == null)
                return NotFound(new { Message = "File not found or access denied" });

            return Ok(file);
        }

        // ========================= SUBMIT =========================
        [HttpPut("{fileId:long}/Submit")]
        public async Task<IActionResult> Submit(long fileId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var studentId))
                return Unauthorized(new { Message = "Invalid token" });

            var submitted = await _service.Submit(fileId, studentId);

            if (!submitted)
                return BadRequest(new { Message = "File not found or already submitted" });

            // Get the file again to return the date
            var file = await _service.GetById(fileId, studentId);

            return Ok(new
            {
                Message = "Patient file submitted successfully",
                FileId = file.FileId,
                StudentId = file.StudentId,
                PatientName = file.PatientName,
                SubmittedDate = file.SubmittedDate.Value.ToString("yyyy-MM-dd HH:mm:ss")
            });
        }

        // ========================= IMAGE SAVE METHOD =========================
        private async Task<string?> SaveImage(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return null;

            var extension = Path.GetExtension(file.FileName).ToLower();

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };

            if (!allowedExtensions.Contains(extension))
                return null;

            var webRoot = _env.WebRootPath;

            if (string.IsNullOrEmpty(webRoot))
                webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

            var uploadsFolder = Path.Combine(webRoot, "Images");

            Directory.CreateDirectory(uploadsFolder);

            var fileName = Guid.NewGuid().ToString() + extension;

            var filePath = Path.Combine(uploadsFolder, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            // ✅ return full absolute URL
            return $"{Request.Scheme}://{Request.Host}/Images/{fileName}";
        }
    }
}