using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oralink.DTOs;
using Oralink.DTOs.Dashboard;
using Oralink.Services;

[ApiController]
[Route("api")]
[Authorize(Roles = "Doctor,Head of Department")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IUserService _userService;
    private readonly IDashboardService _dashboardService;

    public DashboardController(
        AppDbContext dbContext,
        IUserService userService,
        IDashboardService dashboardService)
    {
        _dbContext = dbContext;
        _userService = userService;
        _dashboardService = dashboardService;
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
        var students = await _dashboardService.GetAllStudents();
        return Ok(students);
    }

    // ===============================
    // Student details
    // ===============================

    [HttpGet("students/{id}")]
    public async Task<IActionResult> GetStudentDetails(int id)
    {
        var student = await _dashboardService.GetStudentDetails(id);
        if (student == null) return NotFound();
        return Ok(student);
    }

    // ===============================
    // Student files (submitted only)
    // ===============================

    [HttpGet("students/{id}/files")]
    public async Task<IActionResult> GetStudentFiles(int id)
    {
        var files = await _dbContext.PatientFiles
            .Where(f => f.StudentId == id && f.IsSubmitted) // IMPORTANT
            .ToListAsync();

        var result = files.Select(f => new StudentFileDto
        {
            FileId = f.FileId,
            PatientName = f.PatientName,
            CreationDate = f.CreationDate.ToString("yyyy-MM-dd HH:mm:ss"),
            SubmittedDate = f.SubmittedDate?.ToString("yyyy-MM-dd HH:mm:ss"),  // formatted here
            Graded = f.DoctorGrade.HasValue,
            Grade = f.DoctorGrade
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
            .FirstOrDefaultAsync(f => f.FileId == id && f.IsSubmitted);

        if (file == null)
            return NotFound(new { Message = "File not found" });

        return Ok(file);
    }

    [HttpPatch("file/{id}/grade")]
    public async Task<IActionResult> UpdateGrade(long id, [FromBody] UpdateGradeDto dto)
    {
        var file = await _dbContext.PatientFiles
            .FirstOrDefaultAsync(f => f.FileId == id && f.IsSubmitted);

        if (file == null)
            return NotFound(new { Message = "File not found" });

        // معرفة دور المستخدم
        var userRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        // لو Doctor والدرجة موجودة بالفعل
        if (userRole == "Doctor" && file.DoctorGrade != null)
        {
            return Forbid("Doctor cannot modify an existing grade. Only HOD can update it.");
        }

        // Doctor يمكنه إضافة الدرجة فقط إذا كانت null
        file.DoctorGrade = dto.Grade;
        file.FeedBack = dto.Feedback;

        await _dbContext.SaveChangesAsync();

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
            CreationDate = f.CreationDate.ToString("yyyy-MM-dd HH:mm:ss"),
            SubmittedDate = f.SubmittedDate?.ToString("yyyy-MM-dd HH:mm:ss"),
            Grade = f.DoctorGrade,
            Feedback = f.FeedBack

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
    // Top 5 students
    // ===============================

    [HttpGet("students/top-5")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetTop5Students()
    {
        var students = await _dbContext.Users
            .Where(u => u.Role == "Student")
            .Include(u => u.PatientFiles)
            .ToListAsync();

        var result = students
            .Select(u => new StudentGradeSummaryDto
            {
                Name = u.Name,
                TotalFiles = u.PatientFiles.Count(f => f.IsSubmitted),

                AverageGrade = u.PatientFiles
                    .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                    .Select(f => f.DoctorGrade.Value)
                    .DefaultIfEmpty(0)
                    .Average()
            })
            .OrderByDescending(s => s.AverageGrade)
            .Take(5)
            .ToList();

        return Ok(result);
    }

    // ===============================
    // Bottom 5 students
    // ===============================

    [HttpGet("students/bottom-5")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetBottom5Students()
    {
        var students = await _dbContext.Users
            .Where(u => u.Role == "Student")
            .Include(u => u.PatientFiles)
            .ToListAsync();

        var result = students
            .Select(u => new StudentGradeSummaryDto
            {
                Name = u.Name,
                TotalFiles = u.PatientFiles.Count(f => f.IsSubmitted),

                AverageGrade = u.PatientFiles
                    .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                    .Select(f => f.DoctorGrade.Value)
                    .DefaultIfEmpty(0)
                    .Average()
            })
            .OrderBy(s => s.AverageGrade)
            .Take(5)
            .ToList();

        return Ok(result);
    }

    [HttpGet("students/pass-fail")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetPassFail()
    {
        var data = await _dashboardService.GetPassFailStatistics();
        return Ok(data);
    }

    [HttpGet("students/grade-distribution")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetGradeDistribution()
    {
        var data = await _dashboardService.GetGradeDistribution();
        return Ok(data);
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
            CreationDate = f.CreationDate.ToString("yyyy-MM-dd HH:mm:ss"),
            SubmittedDate = f.SubmittedDate?.ToString("yyyy-MM-dd HH:mm:ss"),
            Grade = f.DoctorGrade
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
            CreationDate = f.CreationDate.ToString("yyyy-MM-dd HH:mm:ss"),
            SubmittedDate = f.SubmittedDate?.ToString("yyyy-MM-dd HH:mm:ss"),
            Grade = f.DoctorGrade
        });

        return Ok(result);
    }
}



