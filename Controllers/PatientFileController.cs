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
        private readonly IPatientFileService _service;

        public PatientFilesController(IPatientFileService service)
        {
            _service = service;
        }

        // ========================= CREATE =========================
        [HttpPost]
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
                PhysicianName = dto.PhysicianName,
                PhysicianPhone = dto.PhysicianPhone,
                LastVisit = dto.LastVisit,
                ReasonForVisit = dto.ReasonForVisit,
                ChiefComplaint = dto.ChiefComplaint,
                Onset = dto.Onset,
                Course = dto.Course,
                Severity = dto.Severity,
                Distribution = dto.Distribution,
                PrecipitatingFactors = dto.PrecipitatingFactors,
                RelievingFactors = dto.RelievingFactors,
                LocationAndRadiation = dto.LocationAndRadiation,
                AssociatedSymptoms = dto.AssociatedSymptoms,
                PreviousTreatment = dto.PreviousTreatment,

                PrePatientImage = preImageUrl ,
                PostPatientImage = postImageUrl ?? null,
                XRay = xRayUrl ?? null,

                DepartmentData = dto.DepartmentData,
                MedicalHistory = dto.MedicalHistory,
                DentalHistory = dto.DentalHistory,

                CreationDate = DateTime.UtcNow,
                IsSubmitted = false
            };

            var fileId = await _service.Create(studentId, patientFile);

            return Ok(new { Message = "Patient file created successfully", FileId = fileId });
        }


        // ========================= UPDATE =========================
        [HttpPut("{fileId:long}")]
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
                PhysicianName = dto.PhysicianName,
                PhysicianPhone = dto.PhysicianPhone,
                LastVisit = dto.LastVisit,
                ReasonForVisit = dto.ReasonForVisit,
                ChiefComplaint = dto.ChiefComplaint,
                Onset = dto.Onset,
                Course = dto.Course,
                Severity = dto.Severity,
                Distribution = dto.Distribution,
                PrecipitatingFactors = dto.PrecipitatingFactors,
                RelievingFactors = dto.RelievingFactors,
                LocationAndRadiation = dto.LocationAndRadiation,
                AssociatedSymptoms = dto.AssociatedSymptoms,
                PreviousTreatment = dto.PreviousTreatment,

                // ✅ If new image uploaded use it, otherwise keep old one
                PrePatientImage = preImageUrl ?? existingFile.PrePatientImage,
                PostPatientImage = postImageUrl ?? existingFile.PostPatientImage,
                XRay = xRayUrl ?? existingFile.XRay,

                DepartmentData = dto.DepartmentData,
                MedicalHistory = dto.MedicalHistory,
                DentalHistory = dto.DentalHistory
            };

            var updated = await _service.Update(fileId, studentId, patientFile);

            if (!updated)
                return NotFound(new { Message = "Patient file not found or not allowed" });

            return Ok(new { Message = "Patient file updated successfully" });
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
        [HttpGet("{fileId:long}")]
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
        [HttpPut("{fileId:long}/submit")]
        public async Task<IActionResult> Submit(long fileId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var studentId))
                return Unauthorized(new { Message = "Invalid token" });

            var submitted = await _service.Submit(fileId, studentId);

            if (!submitted)
                return BadRequest(new { Message = "File not found or already submitted" });

            return Ok(new { Message = "Patient file submitted successfully" });
        }

        // ========================= IMAGE SAVE METHOD =========================
        private async Task<string?> SaveImage(IFormFile? file)
        {
            if (file == null || file.Length == 0 || string.IsNullOrWhiteSpace(file.FileName))
                return null;

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };

            var extension = Path.GetExtension(file.FileName);

            if (string.IsNullOrWhiteSpace(extension) ||
                !allowedExtensions.Contains(extension.ToLower()))
                return null;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/Images");

            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = Guid.NewGuid() + extension;
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            return $"{Request.Scheme}://{Request.Host}/Images/{uniqueFileName}";
        }
    }
}
