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

            // ===== Validate Pre Images =====
            if (dto.PrePatientImages == null || dto.PrePatientImages.Count == 0)
                return BadRequest(new { Message = "At least one Pre image is required." });

            if (dto.PrePatientImages.Count > 5)
                return BadRequest(new { Message = "You can upload up to 5 Pre images only." });

            // ===== Save Pre Images =====
            var preImageUrls = new List<string>();
            foreach (var img in dto.PrePatientImages)
            {
                var url = await SaveImage(img);
                if (url == null)
                    return BadRequest(new { Message = "Invalid image format. Only jpg, jpeg, png allowed." });
                preImageUrls.Add(url);
            }

            // ===== Save Post Images (optional at create) =====
            var postImageUrls = new List<string>();
            if (dto.PostPatientImages != null && dto.PostPatientImages.Count > 0)
            {
                if (dto.PostPatientImages.Count > 5)
                    return BadRequest(new { Message = "You can upload up to 5 Post images only." });

                foreach (var img in dto.PostPatientImages)
                {
                    var url = await SaveImage(img);
                    if (url == null)
                        return BadRequest(new { Message = "Invalid image format. Only jpg, jpeg, png allowed." });
                    postImageUrls.Add(url);
                }
            }

            // ===== Save XRay (optional, single image) =====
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
                PhysicianName = dto.PhysicianName ?? "",
                PhysicianPhone = dto.PhysicianPhone ?? "",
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
                XRay = xRayUrl ?? null,
                DepartmentData = dto.DepartmentData,
                MedicalHistory = dto.MedicalHistory,
                DentalHistory = dto.DentalHistory,
                TreatmentProcedures = dto.TreatmentProcedures ?? "",
                CreationDate = DateTime.UtcNow,
                IsSubmitted = false
            };

            var fileId = await _service.Create(studentId, patientFile, preImageUrls, postImageUrls);

            return Ok(new
            {
                Message = "Patient file created successfully",
                FileId = fileId,
                StudentId = patientFile.StudentId,
                PatientName = patientFile.PatientName,
                CreationDate = patientFile.CreationDate.ToString("yyyy-MM-dd HH:mm:ss")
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

            // Get existing file
            var existingFile = await _service.GetById(fileId, studentId);
            if (existingFile == null)
                return NotFound(new { Message = "File not found or not allowed" });

            // ===== Handle Pre Images =====
            var preImageUrls = new List<string>();
            bool deletePreImages = false;

            if (dto.PrePatientImages != null && dto.PrePatientImages.Count > 0)
            {
                // Student uploaded new Pre images
                if (dto.PrePatientImages.Count > 5)
                    return BadRequest(new { Message = "You can upload up to 5 Pre images only." });

                foreach (var img in dto.PrePatientImages)
                {
                    var url = await SaveImage(img);
                    if (url == null)
                        return BadRequest(new { Message = "Invalid image format. Only jpg, jpeg, png allowed." });
                    preImageUrls.Add(url);
                }

                // Delete old Pre images from server
                var oldPreImages = existingFile.PatientImages.Where(i => i.ImageType == "Pre").ToList();
                foreach (var old in oldPreImages)
                    DeleteImage(old.ImageUrl);
            }
            else if (dto.PrePatientImages != null && dto.PrePatientImages.Count == 0)
            {
                // Student cleared Pre images → delete old from server
                var oldPreImages = existingFile.PatientImages.Where(i => i.ImageType == "Pre").ToList();
                foreach (var old in oldPreImages)
                    DeleteImage(old.ImageUrl);

                deletePreImages = true;
            }
            // else dto.PrePatientImages == null → student didn't touch → keep old

            // ===== Handle Post Images =====
            var postImageUrls = new List<string>();
            bool deletePostImages = false;

            if (dto.PostPatientImages != null && dto.PostPatientImages.Count > 0)
            {
                // Student uploaded new Post images
                if (dto.PostPatientImages.Count > 5)
                    return BadRequest(new { Message = "You can upload up to 5 Post images only." });

                foreach (var img in dto.PostPatientImages)
                {
                    var url = await SaveImage(img);
                    if (url == null)
                        return BadRequest(new { Message = "Invalid image format. Only jpg, jpeg, png allowed." });
                    postImageUrls.Add(url);
                }

                // Delete old Post images from server
                var oldPostImages = existingFile.PatientImages.Where(i => i.ImageType == "Post").ToList();
                foreach (var old in oldPostImages)
                    DeleteImage(old.ImageUrl);
            }
            else if (dto.PostPatientImages != null && dto.PostPatientImages.Count == 0)
            {
                // Student cleared Post images → delete old from server
                var oldPostImages = existingFile.PatientImages.Where(i => i.ImageType == "Post").ToList();
                foreach (var old in oldPostImages)
                    DeleteImage(old.ImageUrl);

                deletePostImages = true;
            }
            // else dto.PostPatientImages == null → student didn't touch → keep old

            // ===== Handle XRay (single image) =====
            var xRayUrl = await SaveImage(dto.XRay);

            if (!string.IsNullOrEmpty(xRayUrl) && !string.IsNullOrEmpty(existingFile.XRay))
                DeleteImage(existingFile.XRay);

            if (dto.XRay == null && !string.IsNullOrEmpty(existingFile.XRay))
            {
                DeleteImage(existingFile.XRay);
                xRayUrl = null;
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
                PhysicianName = dto.PhysicianName ?? "",
                PhysicianPhone = dto.PhysicianPhone ?? "",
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
                XRay = !string.IsNullOrEmpty(xRayUrl) ? xRayUrl : existingFile.XRay,
                DepartmentData = dto.DepartmentData,
                MedicalHistory = dto.MedicalHistory,
                DentalHistory = dto.DentalHistory,
                TreatmentProcedures = dto.TreatmentProcedures
            };

            var updated = await _service.Update(fileId, studentId, patientFile,
                preImageUrls.Count > 0 ? preImageUrls : null,
                postImageUrls.Count > 0 ? postImageUrls : null,
                deletePreImages,
                deletePostImages);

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

            return Ok(new
            {
                file.FileId,
                file.StudentId,
                file.PatientName,
                file.Gender,
                file.MaritalStatus,
                file.BirthDate,
                file.Occupation,
                file.Address,
                file.Phone,
                file.Department,
                file.PhysicianName,
                file.PhysicianPhone,
                file.LastVisit,
                file.ReasonForVisit,
                file.ChiefComplaint,
                file.Onset,
                file.Course,
                file.Severity,
                file.Distribution,
                file.PrecipitatingFactors,
                file.RelievingFactors,
                file.LocationAndRadiation,
                file.AssociatedSymptoms,
                file.PreviousTreatment,
                PrePatientImages = file.PatientImages
        .Where(i => i.ImageType == "Pre")
        .Select(i => i.ImageUrl)
        .ToList(),
                PostPatientImages = file.PatientImages
        .Where(i => i.ImageType == "Post")
        .Select(i => i.ImageUrl)
        .ToList(),
                file.XRay,
                file.DepartmentData,
                file.MedicalHistory,
                file.DentalHistory,
                file.TreatmentProcedures,
                CreationDate = file.CreationDate.ToString("yyyy-MM-dd HH:mm:ss"),
                file.AiGrade,
                file.DoctorGrade,
                file.FeedBack,
                file.IsSubmitted,
                SubmittedDate = file.SubmittedDate != null ? file.SubmittedDate.Value.ToString("yyyy-MM-dd HH:mm:ss") : null
            });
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