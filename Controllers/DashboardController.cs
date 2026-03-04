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


}