using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oralink.DTOs.Supervisor;
using Oralink.DTOs.Supervisor.Oralink.DTOs.Supervisor;
using Oralink.Models;
using Oralink.Services;
using System.Text.Json;


namespace Oralink.Controllers
{
    [Route("api/supervisor")]
    [ApiController]
    public class SupervisorController : ControllerBase
    {
        private readonly AppDbContext _dbContext;


        private readonly INotificationService _notificationService;

        public SupervisorController(
    AppDbContext dbContext,
    INotificationService notificationService)
        {
            _dbContext = dbContext;
            _notificationService = notificationService;
        }


        [HttpGet("students")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetStudents()
        {
            var students = await _dbContext.Users
                .Where(u => u.Role == "Student")
                .Select(s => new StudentsListDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Email = s.Email,
                    FilesCount = _dbContext.PatientFiles
                        .Count(f => f.StudentId == s.Id && !f.IsSubmitted) // ← عد الملفات اللي متسيفة فقط
                })
                .ToListAsync();

            return Ok(students);
        }


        [HttpGet("students/{id}/student-card")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetStudentCard(int id)
        {
            var studentEntity = await _dbContext.Users
                .Include(s => s.PatientFiles) // نحتاج تحميل الملفات
                .FirstOrDefaultAsync(u => u.Role == "Student" && u.Id == id);

            if (studentEntity == null)
                return NotFound(new { Message = "Student not found" });

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            int pendingFilesCount = 0;

            foreach (var file in studentEntity.PatientFiles.Where(f => !f.IsSubmitted && !string.IsNullOrEmpty(f.TreatmentProcedures)))
            {
                var steps = JsonSerializer.Deserialize<List<ProcedureStep>>(file.TreatmentProcedures, options)
                            ?? new List<ProcedureStep>();

                // إذا كان هناك خطوة واحدة على الأقل Pending → الملف يعتبر Pending
                if (steps.Any(step => string.IsNullOrEmpty(step.Status) || step.Status == "pending"))
                    pendingFilesCount++;
            }

            var result = new
            {
                Id = studentEntity.Id,
                Name = studentEntity.Name,
                Email = studentEntity.Email,
                SavedFilesCount = studentEntity.PatientFiles.Count(f => !f.IsSubmitted),
                PendingFilesCount = pendingFilesCount
            };

            return Ok(result);
        }
        // ===============================
        // Get all files of a student by student ID
        // Only show files that are saved but not submitted
        // ===============================

        [HttpGet("students/{id}/files")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetStudentFiles(int id)
        {
            // جلب الملفات الخاصة بالطالب والتي لم يتم submit لها فقط
            var files = await _dbContext.PatientFiles
                .Where(f => f.StudentId == id && !f.IsSubmitted) // <-- ملاحظة: save فقط
                .ToListAsync();

            // تحويلها إلى DTO بسيط
            var result = files.Select(f => new SupervisorStudentFileDto
            {
                FileId = f.FileId,
                PatientName = f.PatientName,
                CreationDate = f.CreationDate
            });

            return Ok(result);
        }
        //****
        [HttpGet("students/file/{fileId}")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetStudentFileById(long fileId)
        {
            var file = await _dbContext.PatientFiles
                .Include(f => f.Student)
                .Include(f => f.PatientImages) // Add this
                .FirstOrDefaultAsync(f => f.FileId == fileId && !f.IsSubmitted);

            if (file == null)
                return NotFound(new { Message = "File not found or already submitted" });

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
                CreationDate = file.CreationDate,
                file.AiGrade,
                file.DoctorGrade,
                file.FeedBack,
                file.IsSubmitted,
                SubmittedDate = file.SubmittedDate,

                student = new
                {
                    name = file.Student.Name
                }
            });
        }
        [HttpGet("all-files-with-last-procedure")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetAllFilesWithLastProcedure()
        {
            var files = await _dbContext.PatientFiles
                .Where(f => !f.IsSubmitted) // فقط الملفات المتسيفة
                .Include(f => f.Student)
                .ToListAsync();

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var result = files.Select(f =>
            {
                List<ProcedureStep> procedures = new();

                if (!string.IsNullOrEmpty(f.TreatmentProcedures))
                {
                    procedures = JsonSerializer.Deserialize<List<ProcedureStep>>(f.TreatmentProcedures, options);
                }

                var lastStep = procedures.LastOrDefault();

                return new
                {
                    FileId = f.FileId,
                    StudentId = f.StudentId,
                    PatientName = f.PatientName,
                    StudentName = f.Student.Name,
                    lastProcedureName = lastStep?.Title ?? "No procedure",
                    StepNumber = procedures.Count
                };
            });

            return Ok(result);
        }



        [HttpGet("procedures/pending")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetPendingProcedures()
        {
            var files = await _dbContext.PatientFiles
                .Where(f => !f.IsSubmitted)
                .Include(f => f.Student)
                .ToListAsync();

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var result = new List<object>();

            foreach (var f in files)
            {
                if (string.IsNullOrEmpty(f.TreatmentProcedures))
                    continue;

                var procedures = JsonSerializer.Deserialize<List<ProcedureStep>>(f.TreatmentProcedures, options)
                                 ?? new List<ProcedureStep>();

                for (int i = 0; i < procedures.Count; i++)
                {
                    var step = procedures[i];

                    if (!string.IsNullOrEmpty(step.Status) && step.Status != "pending")
                        continue;

                    result.Add(new
                    {
                        FileId = f.FileId,
                        StudentId = f.StudentId,
                        PatientName = f.PatientName,
                        StudentName = f.Student.Name,
                        ProcedureTitle = step.Title,
                        StepNumber = i + 1,
                        StepDate = step.Date,
                        Status = step.Status
                    });
                }
            }

            return Ok(result);
        }
       

        [HttpPatch("files/{fileId}/treatment-procedures")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> UpdateTreatmentProcedures(
    long fileId,
    UpdateTreatmentProceduresDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.TreatmentProcedures))
                return BadRequest(new { Message = "TreatmentProcedures cannot be null or empty" });

            var file = await _dbContext.PatientFiles
                .FirstOrDefaultAsync(f => f.FileId == fileId);

            if (file == null)
                return NotFound(new { Message = "File not found" });

            // نجيب الـ Steps القديمة قبل التعديل
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            var oldSteps = string.IsNullOrEmpty(file.TreatmentProcedures)
                ? new List<ProcedureStep>()
                : JsonSerializer.Deserialize<List<ProcedureStep>>(
                    file.TreatmentProcedures, options) ?? new();

            var newSteps = JsonSerializer.Deserialize<List<ProcedureStep>>(
                dto.TreatmentProcedures, options) ?? new();

            // نحدث الـ TreatmentProcedures
            file.TreatmentProcedures = dto.TreatmentProcedures;
            await _dbContext.SaveChangesAsync();

            // ✅ نشوف هل في Step اتغير Status بتاعها
            var supervisorName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;

            for (int i = 0; i < newSteps.Count && i < oldSteps.Count; i++)
            {
                var oldStatus = oldSteps[i].Status;
                var newStatus = newSteps[i].Status;

                // لو الـ Status اتغير من pending لـ approved أو rejected
                if (oldStatus == newStatus) continue;

                if (newStatus == "approved")
                {
                    await _notificationService.SendAsync(
                        studentId: file.StudentId,
                        title: "Step Approved",
                        description: $"Dr. {supervisorName} approved your procedure: {newSteps[i].Title}",
                        type: "StepApproved",
                        relatedFileId: file.FileId
                    );
                }
                else if (newStatus == "rejected")
                {
                    await _notificationService.SendAsync(
                        studentId: file.StudentId,
                        title: "Step Rejected",
                        description: $"Dr. {supervisorName} rejected your procedure: {newSteps[i].Title}",
                        type: "StepRejected",
                        relatedFileId: file.FileId
                    );
                }
            }

            return Ok(new { Message = "Treatment procedures updated successfully" });
        }


    }

}


