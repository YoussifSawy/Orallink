using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oralink.DTOs;
using Oralink.DTOs.TreatmentSteps;
using Oralink.Models;
using Oralink.Services;
using System.Runtime.InteropServices;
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
            //    TreatmentProcedures = dto.TreatmentProcedures ?? "",
                CreationDate = DateTime.UtcNow,
                IsSubmitted = false
            };

            var fileId = await _service.Create(studentId, patientFile, preImageUrls, postImageUrls, dto.TreatmentStep);

            return Ok(new
            {
                Message = "Patient file created successfully",
                FileId = fileId,
                StudentId = patientFile.StudentId,
                PatientName = patientFile.PatientName,
                CreationDate = patientFile.CreationDate,
                FirstStep = new          
                {
                    dto.TreatmentStep.Title,
                    dto.TreatmentStep.Description,
                    dto.TreatmentStep.Date,
                    Status = "pending"
                }

            });
        }//---------//
         // ========================= ADD TREATMENT STEP =========================
        [HttpPost("{fileId:long}/add-step")]
        public async Task<IActionResult> AddStep(long fileId,
            [FromBody] CreateStepDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var studentId))
                return Unauthorized(new { Message = "Invalid token" });

            var (success, error, step) = await _service
                .AddTreatmentStepAsync(fileId, studentId, dto);

            if (!success)
                return BadRequest(new { Message = error });

            return Ok(new
            {
                Message = "Step added successfully, waiting for supervisor approval",
                Step = step
            });
        }

        // ========================= GET STEPS =========================
        [HttpGet("{fileId:long}/steps")]
        [Authorize(Roles = "Student,Supervisor,Doctor,Head of Department")]
        public async Task<IActionResult> GetSteps(long fileId)
        {
            var steps = await _service.GetStepsAsync(fileId);
            return Ok(steps);
        }
        //---//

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

            // ===== Validate Pre Images count =====
            if (dto.PrePatientImages != null && dto.PrePatientImages.Count > 0)
            {
                var currentPreCount = existingFile.PatientImages.Count(i => i.ImageType == "Pre");
                var deletedPreCount = dto.DeletedPreImageUrls?
    .Split(',', StringSplitOptions.RemoveEmptyEntries).Length ?? 0;
                var totalAfterUpdate = currentPreCount - deletedPreCount + dto.PrePatientImages.Count;

                if (totalAfterUpdate > 5)
                    return BadRequest(new { Message = "Total Pre images cannot exceed 5." });
            }

            // ===== Validate Post Images count =====
            if (dto.PostPatientImages != null && dto.PostPatientImages.Count > 0)
            {
                var currentPostCount = existingFile.PatientImages.Count(i => i.ImageType == "Post");
                var deletedPostCount = dto.DeletedPostImageUrls?
                    .Split(',', StringSplitOptions.RemoveEmptyEntries).Length ?? 0;
                var totalAfterUpdate = currentPostCount - deletedPostCount + dto.PostPatientImages.Count;

                if (totalAfterUpdate > 5)
                    return BadRequest(new { Message = "Total Post images cannot exceed 5." });
            }

            // ===== Save New Pre Images =====
            var newPreImageUrls = new List<string>();
            if (dto.PrePatientImages != null && dto.PrePatientImages.Count > 0)
            {
                foreach (var img in dto.PrePatientImages)
                {
                    var url = await SaveImage(img);
                    if (url == null)
                        return BadRequest(new { Message = "Invalid image format. Only jpg, jpeg, png allowed." });
                    newPreImageUrls.Add(url);
                }
            }

            // ===== Save New Post Images =====
            var newPostImageUrls = new List<string>();
            if (dto.PostPatientImages != null && dto.PostPatientImages.Count > 0)
            {
                foreach (var img in dto.PostPatientImages)
                {
                    var url = await SaveImage(img);
                    if (url == null)
                        return BadRequest(new { Message = "Invalid image format. Only jpg, jpeg, png allowed." });
                    newPostImageUrls.Add(url);
                }
            }

            // ===== Delete old Pre images from server =====
            var deletedPreUrls = dto.DeletedPreImageUrls?
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(u => u.Trim())
                .ToList() ?? new List<string>();

            foreach (var url in deletedPreUrls)
                DeleteImage(url);

            // ===== Delete old Post images from server =====
            var deletedPostUrls = dto.DeletedPostImageUrls?
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(u => u.Trim())
                .ToList() ?? new List<string>();

            foreach (var url in deletedPostUrls)
                DeleteImage(url);

            // ===== Handle XRay =====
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
              //  TreatmentProcedures = dto.TreatmentProcedures
            };

            var updated = await _service.Update(
    fileId,
    studentId,
    patientFile,
    newPreImageUrls.Count > 0 ? newPreImageUrls : null,
    newPostImageUrls.Count > 0 ? newPostImageUrls : null,
    deletedPreUrls.Count > 0 ? deletedPreUrls : null,
    deletedPostUrls.Count > 0 ? deletedPostUrls : null
);

            if (!updated)
                return BadRequest(new { Message = "Update failed or total images exceed 5." });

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
                TreatmentSteps = file.TreatmentSteps
             .OrderBy(s => s.CreatedAt)
             .Select(s => new StepResponseDto
             {
                 Id = s.Id,
                 FileId = s.FileId,
                 Title = s.Title,
                 Description = s.Description,
                 Date = s.Date,
                 Status = s.Status,
                 RejectionReason = s.RejectionReason,
                 StepNumber = s.StepNumber,
                 SupervisorName = s.SupervisorName, 
                 CreatedAt = s.CreatedAt
             }).ToList(),
                CreationDate = file.CreationDate,
                file.AiGrade,
                file.DoctorGrade,
                file.FeedBack,
                file.IsSubmitted,
                SubmittedDate = file.SubmittedDate,
                GradedBy = file.GradedBy
            });
        }

        // ========================= SUBMIT =========================
        [HttpPut("{fileId:long}/Submit")]
        public async Task<IActionResult> Submit(long fileId)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var studentId))
                return Unauthorized(new { Message = "Invalid token" });

            var file = await _service.GetById(fileId, studentId);
            if (file == null)
                return NotFound(new { Message = "File not found" });

            if (file.IsSubmitted)
                return BadRequest(new { Message = "File is already submitted" });

            // ===== Deadline Check =====
            var deadlineSettings = await _service.GetDeadlineSettings();
            bool isLate = false;

            if (deadlineSettings != null && deadlineSettings.IsEnabled && deadlineSettings.DeadlineDate.HasValue)
            {
                var egyptTimeZone = OperatingSystem.IsWindows()
                    ? TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time")
                    : TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

                if (DateTime.UtcNow > deadlineSettings.DeadlineDate.Value)
                {
                    if (!deadlineSettings.IsAllowed)
                    {
                        // Blocked: late submissions not permitted
                        var deadlineEgypt = TimeZoneInfo.ConvertTimeFromUtc(
                            deadlineSettings.DeadlineDate.Value, egyptTimeZone);

                        return BadRequest(new
                        {
                            Message = $"Submission deadline has passed. The deadline was {deadlineEgypt:yyyy-MM-dd HH:mm:ss} (Egypt Time)."
                        });
                    }

                    // Allowed but late
                    isLate = true;
                }
            }
        

            // ===== Check Post images =====
            var hasPostImage = file.PatientImages.Any(i => i.ImageType == "Post");
            if (!hasPostImage)
                return BadRequest(new { Message = "At least one Post image is required before submitting." });

            var submitted = await _service.Submit(fileId, studentId);

            if (!submitted)
                return BadRequest(new { Message = "Failed to submit file." });
            if (isLate)
            {
                var fileToUpdate = await _service.GetById(fileId, studentId);
                fileToUpdate.IsLate = true;
                await _service.SetIsLateAsync(fileId);
            }
            var updatedFile = await _service.GetById(fileId, studentId);

            return Ok(new
            {
                Message = isLate
         ? "Patient file submitted successfully, but this submission is LATE."
         : "Patient file submitted successfully",
                IsLate = isLate,
                FileId = updatedFile.FileId,
                StudentId = updatedFile.StudentId,
                PatientName = updatedFile.PatientName,
                SubmittedDate = updatedFile.SubmittedDate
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