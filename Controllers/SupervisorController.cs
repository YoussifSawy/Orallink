using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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

        public SupervisorController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        /*  [HttpGet("students")]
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
                          .Count(f => f.StudentId == s.Id)
                  })
                  .ToListAsync();

              return Ok(students);
          }*/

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

        /* [HttpGet("students/student-card")]
     [Authorize(Roles = "Supervisor")]
     public async Task<IActionResult> GetStudentCards()
     {
         var students = await _dbContext.Users
             .Where(u => u.Role == "Student")
             .Select(s => new
             {
                 Name = s.Name,
                 Email = s.Email,
                 SavedFilesCount = s.PatientFiles.Count(f => !f.IsSubmitted) // الملفات اللي متعملهاش submit
             })
             .ToListAsync();

         return Ok(students);
     }*/
        [HttpGet("students/{id}/student-card")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetStudentCard(int id)
        {
            var student = await _dbContext.Users
                .Where(u => u.Role == "Student" && u.Id == id)
                .Select(s => new
                {
                    Id = s.Id,
                    Name = s.Name,
                    Email = s.Email,

                    // الملفات المتسيفة فقط
                    SavedFilesCount = s.PatientFiles.Count(f => !f.IsSubmitted),

                    // الملفات اللي فيها steps محتاجة approve
                    PendingFilesCount = s.PatientFiles.Count(f =>
                        !f.IsSubmitted &&
                        f.TreatmentProcedures != null &&
                        f.TreatmentProcedures != "")
                })
                .FirstOrDefaultAsync();

            if (student == null)
                return NotFound(new { Message = "Student not found" });

            return Ok(student);
        }
        // ===============================
        // Get all files of a student by student ID
        // Only show files that are saved but not submitted
        // ===============================
        /*[HttpGet("students/{studentId}/files")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> GetStudentFiles(int studentId)
        {
            var files = await _dbContext.PatientFiles
                .Where(f => f.StudentId == studentId && !f.IsSubmitted) // show only saved files
                .Select(f => new StudentFileDto
                {
                    FileId = f.FileId,
                    PatientName = f.PatientName,
                    CreationDate = f.CreationDate.ToString("yyyy-MM-dd HH:mm:ss")
                })
                .ToListAsync();

            if (!files.Any())
                return NotFound(new { Message = "No saved files found for this student" });

            return Ok(files);
        }*/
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
                CreationDate = f.CreationDate.ToString("yyyy-MM-dd HH:mm:ss") // formatted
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
                file.PrePatientImage,
                file.PostPatientImage,
                file.XRay,
                file.DepartmentData,
                file.MedicalHistory,
                file.DentalHistory,
                file.TreatmentProcedures,
                file.CreationDate,
                file.AiGrade,
                file.DoctorGrade,
                file.FeedBack,
                file.IsSubmitted,
                file.SubmittedDate,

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
            .Where(f => !f.IsSubmitted) // الملفات المتسيفة فقط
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

            var procedures = JsonSerializer.Deserialize<List<ProcedureStep>>(f.TreatmentProcedures, options);

            for (int i = 0; i < procedures.Count; i++)
            {
                var step = procedures[i];

                result.Add(new
                {
                    FileId = f.FileId,
                    StudentId = f.StudentId,
                    PatientName = f.PatientName,
                    StudentName = f.Student.Name,
                    ProcedureTitle = step.Title,
                    StepNumber = i + 1,
                    StepDate = step.Date
                });
            }
        }

        return Ok(result);
    }



}

}


