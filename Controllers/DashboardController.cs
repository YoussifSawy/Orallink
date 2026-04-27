using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oralink.DTOs;
using Oralink.DTOs.Dashboard;
using Oralink.Models;
using Oralink.Services;
using System.Security.Claims;

[ApiController]
[Route("api")]
[Authorize(Roles = "Doctor,Head of Department")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IUserService _userService;
    private readonly IDashboardService _dashboardService;
    private readonly IPatientFileService _patientFileService;
    private readonly IWebHostEnvironment _env; 
    private readonly INotificationService _notificationService;


    public DashboardController(
     AppDbContext dbContext,
     IUserService userService,
     IDashboardService dashboardService,
     IPatientFileService patientFileService,
     INotificationService notificationService,
     IWebHostEnvironment env) 
    {
        _dbContext = dbContext;
        _userService = userService;
        _dashboardService = dashboardService;
        _patientFileService = patientFileService;
        _notificationService = notificationService;
        _env = env; 

    }

    // ===============================
    // Overview statistics
    // ===============================

    [HttpGet("overview")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetOverview()
    {
        var data = await _dashboardService.GetOverview();
        return Ok(data);
    }

    [HttpGet("students")]
    public async Task<IActionResult> GetAllStudents()
    {
        var studentsWithFiles = await _dbContext.Users
            .Where(u => u.Role == "Student")
            .GroupJoin(
                _dbContext.PatientFiles.Where(f => f.IsSubmitted),
                student => student.Id,
                file => file.StudentId,
                (student, files) => new StudentSummaryDto
                {
                    StudentId = student.Id,
                    Name = student.Name,
                    Email = student.Email,
                    SubmittedFilesCount = files.Count()
                }
            )
            .ToListAsync();

        return Ok(studentsWithFiles);
    }

    // ===============================
    // Student details
    // ===============================

    [HttpGet("students/{id}")]
    public async Task<IActionResult> GetStudentDetails(int id)
    {
        var studentEntity = await _dbContext.Users
            .Include(u => u.PatientFiles)
            .FirstOrDefaultAsync(u => u.Id == id && u.Role == "Student");

        if (studentEntity == null)
            return NotFound(new { Message = "Student not found" });

        var submittedFilesCount = studentEntity.PatientFiles.Count(f => f.IsSubmitted);
        var gradedFiles = studentEntity.PatientFiles
            .Where(f => f.IsSubmitted && f.DoctorGrade != null)
            .ToList();

        var gradedFilesCount = gradedFiles.Count;
        var averageGrade = gradedFilesCount > 0 ? gradedFiles.Average(f => f.DoctorGrade.Value) : 0;

        var studentDto = new StudentSummaryDto
        {
            StudentId = studentEntity.Id,
            Name = studentEntity.Name,
            Email = studentEntity.Email,
            SubmittedFilesCount = submittedFilesCount,
            GradedFilesCount = gradedFilesCount,
            AverageGrade = averageGrade
        };

        return Ok(studentDto);
    }

    // ===============================
    // Student files (submitted only)
    // ===============================

    [HttpGet("students/{id}/files")]
    public async Task<IActionResult> GetStudentFiles(int id)
    {
        var files = await _patientFileService.GetSubmittedByStudentId(id); 

        var result = files.Select(f => new StudentFileDto
        {
            FileId = f.FileId,
            PatientName = f.PatientName,
            CreationDate = f.CreationDate,
            SubmittedDate = f.SubmittedDate,
            Graded = f.DoctorGrade.HasValue,
            Grade = f.DoctorGrade,
            IsLate = f.IsLate
        });

        return Ok(result);
    }

    // ===============================
    // Get file by id (submitted only)
    // ===============================

    [HttpGet("file/{id}")]
    public async Task<IActionResult> GetFileById(long id)
    {
        var file = await _dbContext.PatientFiles
      .Include(f => f.Student)
      .Include(f => f.PatientImages)
      .Include(f => f.TreatmentSteps) 

      .FirstOrDefaultAsync(f => f.FileId == id && f.IsSubmitted);

        if (file == null)
            return NotFound(new { Message = "File not found" });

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
            file.IsLate,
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
           //--//
            TreatmentSteps = file.TreatmentSteps
            .OrderBy(s => s.CreatedAt)
            .Select(s => new
            {
                s.Id,
                s.Title,
                s.Description,
                s.Date,
                s.Status,
                s.RejectionReason,
                s.StepNumber,
                s.SupervisorName,
                s.CreatedAt
            }).ToList(),
            //--//
          
            CreationDate = file.CreationDate,
            file.AiGrade,
            file.DoctorGrade,
            file.FeedBack,
            file.IsSubmitted,
            SubmittedDate = file.SubmittedDate,
            Student = new { file.Student.Name },
            GradedBy = file.GradedBy
        });
    }

   

    [HttpPatch("file/{id}/grade")]
    public async Task<IActionResult> UpdateGrade(long id, [FromBody] UpdateGradeDto dto)
    {
        var file = await _dbContext.PatientFiles
            .FirstOrDefaultAsync(f => f.FileId == id && f.IsSubmitted);

        if (file == null)
            return NotFound(new { Message = "File not found" });

        var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

        if (userRole == "Doctor" && file.DoctorGrade != null)
            return Forbid();

        file.DoctorGrade = dto.Grade;
        file.FeedBack = dto.Feedback;
        var userName = User.FindFirst(ClaimTypes.Name)!.Value;
        file.GradedBy = userName;

        await _dbContext.SaveChangesAsync();

        
        var title = "Your file has been corrected";
        var description = $"Dr. {userName} graded your file. Grade: {dto.Grade}/10";

        await _notificationService.SendAsync(
            studentId: file.StudentId,
            title: title,
            description: description,
            type: "FileGraded",
            relatedFileId: file.FileId
        );

        return Ok(new
        {
            Message = "Grade updated successfully",
            FileId = file.FileId,
            Grade = file.DoctorGrade,
            Feedback = file.FeedBack
        });
    }

    // ===============================
    // Get all submitted files
    // ===============================

    [HttpGet("files")]
    public async Task<IActionResult> GetAllFiles()
    {
        var files = await _dbContext.PatientFiles
            .Where(f => f.IsSubmitted)
            .Include(f => f.Student)
            .ToListAsync();

        var result = files.Select(f => new AllFilesDto
        {
            StudentId = f.StudentId,
            FileId = (int)f.FileId,
            StudentName = f.Student.Name,
            PatientName = f.PatientName,
            CreationDate = f.CreationDate,
            SubmittedDate = f.SubmittedDate,
            Grade = f.DoctorGrade,
            Feedback = f.FeedBack,
            IsLate = f.IsLate  

        });

        return Ok(result);
    }

    [HttpGet("files/late")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetLateFiles()
    {
        var files = await _dbContext.PatientFiles
            .Where(f => f.IsSubmitted && f.IsLate)
            .Include(f => f.Student)
            .ToListAsync();

        var result = files.Select(f => new AllFilesDto
        {
            StudentId = f.StudentId,
            FileId = (int)f.FileId,
            StudentName = f.Student.Name,
            PatientName = f.PatientName,
            CreationDate = f.CreationDate,
            SubmittedDate = f.SubmittedDate,
            Grade = f.DoctorGrade,
            Feedback = f.FeedBack,
            IsLate = f.IsLate
        });

        return Ok(result);
    }
    // ===============================
    // Files status count
    // ===============================

    [HttpGet("files/status-count")]
    public async Task<IActionResult> GetFilesStatusCount()
    {
        var totalFiles = await _dbContext.PatientFiles
            .CountAsync(f => f.IsSubmitted);

        var gradedFiles = await _dbContext.PatientFiles
            .CountAsync(f => f.IsSubmitted && f.DoctorGrade != null);

        var notGradedFiles = totalFiles - gradedFiles;


        return Ok(new
        {
            GradedFiles = gradedFiles,
            NotGradedFiles = notGradedFiles
        });
    }

    [HttpGet("overview-full")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetOverviewFull()
    {
        var data = await _dashboardService.GetStatistics();
        return Ok(data);
    }

    // ===============================
    // Top 5 Students
    // ===============================
    [HttpGet("students/top-5")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetTop5Students()
    {
        // Include patient files to avoid EF Core translation issues
        var students = await _dbContext.Users
            .Where(u => u.Role == "Student")
            .Include(u => u.PatientFiles)
            .ToListAsync();

        var top5 = students
     .Select(u =>
     {
         var gradedFiles = u.PatientFiles
             .Where(f => f.IsSubmitted && f.DoctorGrade.HasValue)
             .ToList();

         return new StudentGradeSummaryDto
         {
             Name = u.Name,
             TotalFiles = gradedFiles.Count,
             AverageGrade = gradedFiles.Any()? gradedFiles.Average(f => f.DoctorGrade.Value): (double?)null
         };
     })
     .Where(s => s.AverageGrade.HasValue) 
     .OrderByDescending(s => s.AverageGrade)
     .Take(5)
     .ToList();

        return Ok(top5);
    }

    // ===============================
    // Bottom 5 Students
    // ===============================
    [HttpGet("students/bottom-5")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetBottom5Students()
    {
        var students = await _dbContext.Users
            .Where(u => u.Role == "Student")
            .Include(u => u.PatientFiles)
            .ToListAsync();

        var bottom5 = students
    .Select(u =>
    {
        var gradedFiles = u.PatientFiles
            .Where(f => f.IsSubmitted && f.DoctorGrade.HasValue)
            .ToList();

        return new StudentGradeSummaryDto
        {
            Name = u.Name,
            TotalFiles = gradedFiles.Count,
            AverageGrade = gradedFiles.Any() ? gradedFiles.Average(f => f.DoctorGrade.Value): (double?)null
        };
    })
    .Where(s => s.AverageGrade.HasValue) 
    .OrderBy(s => s.AverageGrade)
    .Take(5)
    .ToList();

        return Ok(bottom5);
    }

    // ===============================
    // Pass/Fail Stats
    // ===============================
    [HttpGet("students/pass-fail")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetPassFailStats()
    {
        var students = await _dbContext.Users
            .Where(u => u.Role == "Student")
            .Include(u => u.PatientFiles)
            .ToListAsync();

        int passCount = 0, failCount = 0;

        foreach (var student in students)
        {
            // Only consider submitted files with grades
            var gradedFiles = student.PatientFiles
                .Where(f => f.IsSubmitted && f.DoctorGrade.HasValue)
                .Select(f => f.DoctorGrade.Value)
                .ToList();

            // Ignore students with no graded files
            if (!gradedFiles.Any())
                continue;

            // Calculate average
            double averageGrade = gradedFiles.Average();
            // In GetPassFailStats()
            if (averageGrade >= 6)  // was 60
                passCount++;
            else
                failCount++;
        }

        return Ok(new
        {
            passPercentage = passCount,
            failPercentage = failCount
        });
    }

    // ===============================
    // Grade Distribution
    // ===============================
    [HttpGet("students/grade-distribution")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetGradeDistribution()
    {
        var studentAverages = await _dbContext.PatientFiles
            .Where(f => f.IsSubmitted && f.DoctorGrade.HasValue)
            .GroupBy(f => f.StudentId)
            .Select(g => new
            {
                Average = g.Average(f => f.DoctorGrade.Value)
            })
            .ToListAsync();

        var distribution = new
        {
            // In GetGradeDistribution()
            count0to5 = studentAverages.Count(s => s.Average >= 0 && s.Average < 6),
            count6to7 = studentAverages.Count(s => s.Average >= 6 && s.Average < 8),
            count8to9 = studentAverages.Count(s => s.Average >= 8 && s.Average < 10),
            count10 = studentAverages.Count(s => s.Average == 10)
        };

        return Ok(distribution);
    }
    [HttpGet("files/graded")]
    public async Task<IActionResult> GetGradedFiles()
    {
        var files = await _dbContext.PatientFiles
            .Where(f => f.IsSubmitted && f.DoctorGrade != null)
            .Include(f => f.Student)
            .ToListAsync();

        var result = files.Select(f => new FileStatusDto
        {
            FileId = (int)f.FileId,
            StudentId = f.StudentId,
            StudentName = f.Student.Name,
            PatientName = f.PatientName,
            CreationDate = f.CreationDate,
            SubmittedDate = f.SubmittedDate,
            Grade = f.DoctorGrade,
            IsLate = f.IsLate 
        });

        return Ok(result);
    }

    [HttpGet("files/not-graded")]
    public async Task<IActionResult> GetNotGradedFiles()
    {
        var files = await _dbContext.PatientFiles
            .Where(f => f.IsSubmitted && f.DoctorGrade == null)
            .Include(f => f.Student)
            .ToListAsync();

        var result = files.Select(f => new FileStatusDto
        {
            FileId = (int)f.FileId,
            StudentId = f.StudentId,
            StudentName = f.Student.Name,
            PatientName = f.PatientName,
            CreationDate = f.CreationDate,
            SubmittedDate = f.SubmittedDate,
            Grade = f.DoctorGrade,
            IsLate = f.IsLate
        });

        return Ok(result);
    }

    [HttpDelete("file/{id}")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> DeleteFile(long id)
    {
        var file = await _dbContext.PatientFiles
            .Include(f => f.PatientImages) // ✅ include images
            .FirstOrDefaultAsync(f => f.FileId == id);

        if (file == null)
            return NotFound(new { Message = "File not found" });

        // ✅ Delete images from server
        foreach (var image in file.PatientImages)
            DeleteImageFromServer(image.ImageUrl);

        // ✅ Delete XRay from server
        if (!string.IsNullOrEmpty(file.XRay))
            DeleteImageFromServer(file.XRay);

        // ✅ EF Core will delete PatientImages from DB automatically (cascade)
        _dbContext.PatientFiles.Remove(file);
        await _dbContext.SaveChangesAsync();

        return Ok(new { Message = "File deleted successfully" });
    }

    // ✅ Add this helper method to DashboardController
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

    // ===============================
    // Deadline Settings
    // ===============================

    [HttpGet("deadline")]
    public async Task<IActionResult> GetDeadline()
    {
        var settings = await _dbContext.DeadlineSettings.FirstOrDefaultAsync();

        return Ok(new
        {
            IsEnabled = settings?.IsEnabled ?? false,
            DeadlineDate = settings?.DeadlineDate,  // returns DateTime? → converter formats it
            IsAllowed = settings?.IsAllowed ?? false  
        });
    }

    [HttpPut("set-deadline")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> SetDeadline([FromBody] DeadlineDto dto)
    {
        if (dto.IsEnabled && string.IsNullOrEmpty(dto.DeadlineDate))
            return BadRequest(new { Message = "DeadlineDate is required when enabling the deadline." });

        // ✅ Move egyptTimeZone here — outside the if block
        var egyptTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo"
        );

        DateTime? parsedDateUtc = null;

        if (!string.IsNullOrEmpty(dto.DeadlineDate))
        {
            if (!DateTime.TryParseExact(dto.DeadlineDate, "yyyy-MM-dd HH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var tempDate))
            {
                return BadRequest(new { Message = "Invalid date format. Use yyyy-MM-dd HH:mm:ss" });
            }

            // Convert Egypt → UTC for validation
            var tempDateUtc = TimeZoneInfo.ConvertTimeToUtc(tempDate, egyptTimeZone);

            if (tempDateUtc <= DateTime.UtcNow)
                return BadRequest(new { Message = "DeadlineDate must be a future date." });

            parsedDateUtc = tempDateUtc; // ✅ store as UTC
        }

        var settings = await _dbContext.DeadlineSettings.FirstOrDefaultAsync();
        if (settings == null)
        {
            settings = new DeadlineSettings();
            _dbContext.DeadlineSettings.Add(settings);
        }

        settings.IsEnabled = dto.IsEnabled;
        settings.DeadlineDate = dto.IsEnabled ? parsedDateUtc : null; // ✅ UTC in DB
        settings.IsAllowed = dto.IsAllowed; // ✅ add this line

        await _dbContext.SaveChangesAsync();

        if (dto.IsEnabled && parsedDateUtc.HasValue)
        {
            // Convert UTC → Egypt for the message
          //  var egyptTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
             //   OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo");

            var deadlineEgypt = TimeZoneInfo.ConvertTimeFromUtc(
                parsedDateUtc.Value, egyptTimeZone);

            await _notificationService.SendToAllStudentsAsync(
                title: "Submission Deadline Set",
                description: $"The HOD has set a submission deadline: {deadlineEgypt:yyyy-MM-dd HH:mm:ss} (Egypt Time). Make sure to submit your files before this date.",
                type: "Deadline"
            );
        }

        return Ok(new
        {
            Message = dto.IsEnabled ? "Deadline set successfully." : "Deadline removed. Students can submit anytime.",
            IsEnabled = settings.IsEnabled,
            DeadlineDate = settings.DeadlineDate, // converter converts UTC → Egypt automatically
            IsAllowed = settings?.IsAllowed ?? false // ✅ add this

        });
    }


}



