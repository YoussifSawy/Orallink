using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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

    [HttpGet("overview")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetStatistics()
    {
        var result = await _dashboardService.GetStatistics();
        return Ok(result);
    }

    [HttpGet("students")]
    public async Task<IActionResult> GetAllStudents()
    {
        var result = await _dashboardService.GetAllStudents();
        return Ok(result);
    }

    [HttpGet("students/{id}")]
    public async Task<IActionResult> GetStudentDetails(int id)
    {
        var result = await _dashboardService.GetStudentDetails(id);
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpGet("students/{id}/files")]
    public async Task<IActionResult> GetStudentFiles(int id)
    {
        var result = await _dashboardService.GetStudentFiles(id);
        return Ok(result);
    }

   [HttpGet("file/{id}")]
[Authorize(Roles = "Doctor,Head of Department")]
public async Task<IActionResult> GetFileById(long id)
{
    var file = await _dbContext.PatientFiles
        .Include(f => f.Student)
        .FirstOrDefaultAsync(f => f.FileId == id);

    if (file == null)
        return NotFound(new { Message = "File not found" });

    return Ok(file);
}

    [HttpPost("file/{id}/grade")]
    [Authorize(Roles = "Doctor,Head of Department")]
    public async Task<IActionResult> AddGrade(long id, [FromBody] GiveGradeDto dto)
    {
        var file = await _dbContext.PatientFiles.FindAsync(id);

        if (file == null)
            return NotFound(new { Message = "File not found" });

        if (!file.IsSubmitted)
            return BadRequest(new { Message = "File is not submitted yet" });

        if (file.DoctorGrade != null)
            return BadRequest(new { Message = "Grade already assigned. Use PUT to update." });

        file.DoctorGrade = dto.Grade;

        await _dbContext.SaveChangesAsync();

        return Ok(new
        {
            Message = "Grade added successfully",
            Grade = file.DoctorGrade
        });
    }

    [HttpPut("file/{id}/grade")]

    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GiveGrade(long id, [FromBody] GiveGradeDto dto)
    {
        var file = await _dbContext.PatientFiles.FindAsync(id);

        if (file == null)
            return NotFound(new { Message = "File not found" });

        if (!file.IsSubmitted)
            return BadRequest(new { Message = "File is not submitted yet" });

        // نحط درجة الدكتور
        file.DoctorGrade = dto.Grade;

        await _dbContext.SaveChangesAsync();

        return Ok(new
        {
            Message = "Grade added successfully",
            FileId = file.FileId,
            Grade = file.DoctorGrade
        });
    }
    //****
    // This about end point is related to  GetAllFiles()
    [HttpGet("files")]
    public async Task<IActionResult> GetAllFiles()
    {
        var result = await _dashboardService.GetAllFiles();
        return Ok(result);
    }
    //***
    // this is end point is related to count
    [HttpGet("files/status-count")]
    [Authorize(Roles = "Doctor,Head of Department")]
    public async Task<IActionResult> GetFilesStatusCount()
    {
        var totalFiles = await _dbContext.PatientFiles.CountAsync();
        var gradedFiles = await _dbContext.PatientFiles.CountAsync(f => f.DoctorGrade != null);
        var notGradedFiles = totalFiles - gradedFiles;

        return Ok(new
        {
            GradedFiles = gradedFiles,
            NotGradedFiles = notGradedFiles
        });
    }
    //***
    // [HttpGet("overview-full")]
    [HttpGet("overview-full")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetFullOverview()
    {
        // عدد الطلاب
        var totalStudents = await _dbContext.Users.CountAsync(u => u.Role == "Student");

        // عدد المشرفين / Supervisors
        var totalSupervisors = await _dbContext.Users.CountAsync(u => u.Role == "Doctor");

        // عدد الملفات الكلي
        var totalFiles = await _dbContext.PatientFiles.CountAsync();

        // عدد الملفات المتصححة
        var gradedFiles = await _dbContext.PatientFiles.CountAsync(f => f.DoctorGrade != null);

        // عدد الملفات الغير متصححة
        var ungradedFiles = totalFiles - gradedFiles;

        // حساب المتوسط
        var grades = await _dbContext.PatientFiles
            .Where(f => f.DoctorGrade != null)
            .Select(f => f.DoctorGrade)
            .ToListAsync();

        var numericGrades = grades
            .Where(g => g.HasValue)
            .Select(g => g.Value)
            .ToList();

        var avgGrade = numericGrades.Any() ? numericGrades.Average() : 0;

        return Ok(new
        {
            TotalStudents = totalStudents,
            TotalSupervisors = totalSupervisors,
            TotalFiles = totalFiles,
            GradedFiles = gradedFiles,
            UngradedFiles = ungradedFiles,
            AverageGrade = Math.Round(avgGrade, 2)
        });
    }
    // top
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
                TotalFiles = u.PatientFiles.Count,
                AverageGrade = u.PatientFiles
                    .Where(f => f.DoctorGrade != null)
                    .Select(f => f.DoctorGrade.Value)
                    .DefaultIfEmpty(0)
                    .Average()
            })
            .OrderByDescending(s => s.AverageGrade)
            .Take(5)
            .ToList();

        return Ok(result);
    }
    //down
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
                TotalFiles = u.PatientFiles.Count,
                AverageGrade = u.PatientFiles
                    .Where(f => f.DoctorGrade != null)
                    .Select(f => f.DoctorGrade.Value)
                    .DefaultIfEmpty(0)
                    .Average()
            })
            .OrderBy(s => s.AverageGrade)
            .Take(5)
            .ToList();

        return Ok(result);
    }


}