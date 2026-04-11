using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oralink.DTOs.Supervisor;
using Oralink.DTOs.Supervisor.Oralink.DTOs.Supervisor;
using Oralink.DTOs.TreatmentSteps;
using Oralink.Models;
using Oralink.Services;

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
                        .Count(f => f.StudentId == s.Id && !f.IsSubmitted)
                })
                .ToListAsync();

            return Ok(students);
        }

       
        [HttpGet("students/{id}/student-card")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetStudentCard(int id)
        {
            var studentEntity = await _dbContext.Users
                .Include(s => s.PatientFiles)
                    .ThenInclude(f => f.TreatmentSteps) 
                .FirstOrDefaultAsync(u => u.Role == "Student" && u.Id == id);

            if (studentEntity == null)
                return NotFound(new { Message = "Student not found" });

            int pendingFilesCount = 0;

            foreach (var file in studentEntity.PatientFiles.Where(f => !f.IsSubmitted))
            {
                
                var lastStep = file.TreatmentSteps
                    .OrderByDescending(s => s.CreatedAt)
                    .FirstOrDefault();

                if (lastStep != null && lastStep.Status == "pending")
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

       
        [HttpGet("students/{id}/files")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetStudentFiles(int id)
        {
            var files = await _dbContext.PatientFiles
                .Where(f => f.StudentId == id && !f.IsSubmitted)
                .ToListAsync();

            var result = files.Select(f => new SupervisorStudentFileDto
            {
                FileId = f.FileId,
                PatientName = f.PatientName,
                CreationDate = f.CreationDate
            });

            return Ok(result);
        }

        [HttpGet("students/file/{fileId}")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetStudentFileById(long fileId)
        {
            var file = await _dbContext.PatientFiles
                .Include(f => f.Student)
                .Include(f => f.PatientImages)
                .Include(f => f.TreatmentSteps) 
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
                Student = new { file.Student.Name }
            });
        }

       
        [HttpGet("all-files-with-last-procedure")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetAllFilesWithLastProcedure()
        {
            var files = await _dbContext.PatientFiles
                .Where(f => !f.IsSubmitted)
                .Include(f => f.Student)
                .Include(f => f.TreatmentSteps) 
                .ToListAsync();

            var result = files.Select(f =>
            {
                var lastStep = f.TreatmentSteps
                    .OrderByDescending(s => s.CreatedAt)
                    .FirstOrDefault();

                
                var approvedCount = f.TreatmentSteps
                    .Count(s => s.Status == "approved");

                return new
                {
                    FileId = f.FileId,
                    StudentId = f.StudentId,
                    PatientName = f.PatientName,
                    StudentName = f.Student.Name,
                    LastProcedureName = lastStep?.Title ?? "No procedure",
                    LastProcedureStatus = lastStep?.Status ?? "none",
                    LastProcedureSupervisorName = lastStep?.SupervisorName,
                    ApprovedStepsCount = approvedCount,
                    TotalStepsCount = f.TreatmentSteps.Count
                };
            });

            return Ok(result);
        }

        
        [HttpGet("procedures/pending")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetPendingProcedures()
        {
           
            var pendingSteps = await _dbContext.TreatmentSteps
                .Where(s => s.Status == "pending")
                .Include(s => s.PatientFile)
                    .ThenInclude(f => f.Student)
                .Where(s => !s.PatientFile.IsSubmitted)
                .ToListAsync();

            var result = pendingSteps.Select(s => new
            {
                StepId = s.Id,
                FileId = s.FileId,
                StudentId = s.PatientFile.StudentId,
                PatientName = s.PatientFile.PatientName,
                StudentName = s.PatientFile.Student.Name,
                ProcedureTitle = s.Title,
                ProcedureDescription = s.Description,
                StepDate = s.Date,
                Status = s.Status,
                CreatedAt = s.CreatedAt
            });

            return Ok(result);
        }

       
        [HttpPatch("steps/{stepId}/review")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> ReviewStep(
            long stepId,
            [FromBody] ApproveRejectStepDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (dto.Status == "rejected"
                && string.IsNullOrWhiteSpace(dto.RejectionReason))
                return BadRequest(new
                {
                    Message = "RejectionReason is required when rejecting a step"
                });

            var step = await _dbContext.TreatmentSteps
                .Include(s => s.PatientFile)
                .FirstOrDefaultAsync(s => s.Id == stepId);

            if (step == null)
                return NotFound(new { Message = "Step not found" });

           
            var lastStep = await _dbContext.TreatmentSteps
                .Where(s => s.FileId == step.FileId)
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync();

            if (lastStep?.Id != stepId)
                return BadRequest(new
                {
                    Message = "Can only review the last step"
                });

           
            if (step.Status != "pending")
                return BadRequest(new
                {
                    Message = $"This step is already {step.Status} and cannot be modified"
                });


            var supervisorName = User.FindFirst(
    System.Security.Claims.ClaimTypes.Name)?.Value;

            step.Status = dto.Status;
            step.RejectionReason = dto.RejectionReason;
            step.SupervisorName = supervisorName;

            


            if (dto.Status == "approved")
            {
                var approvedCount = await _dbContext.TreatmentSteps
                    .CountAsync(s => s.FileId == step.FileId
                                  && s.Status == "approved");
                step.StepNumber = approvedCount + 1;
            }


            await _dbContext.SaveChangesAsync();

            
           
            if (dto.Status == "approved")
            {
                await _notificationService.SendAsync(
                    studentId: step.PatientFile.StudentId,
                    title: "Step Approved",
                    description: $"Dr. {supervisorName} approved your procedure: {step.Title}. This is Step #{step.StepNumber}",
                    type: "StepApproved",
                    relatedFileId: step.FileId
                );
            }
            else
            {
                await _notificationService.SendAsync(
                    studentId: step.PatientFile.StudentId,
                    title: "Step Rejected",
                    description: $"Dr. {supervisorName} rejected your procedure: {step.Title}. Reason: {dto.RejectionReason}",
                    type: "StepRejected",
                    relatedFileId: step.FileId
                );
            }

            return Ok(new
            {
                Message = $"Step {dto.Status} successfully",
                StepId = step.Id,
                FileId = step.FileId,
                StudentId = step.PatientFile.StudentId,
                StepTitle = step.Title,
                Status = step.Status,
                StepNumber = step.StepNumber,
                RejectionReason = step.RejectionReason,
                SupervisorName = supervisorName 
            });
        }
    }
}