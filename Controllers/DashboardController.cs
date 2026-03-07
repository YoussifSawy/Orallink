using DocumentFormat.OpenXml.InkML;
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
    /*last change
    [HttpGet("overview")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetStatistics()
    {
        var result = await _dashboardService.GetStatistics();
        return Ok(result);
    }*/
    [HttpGet("overview")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetOverview()
    {
        var data = await _dashboardService.GetOverview();
        return Ok(data);
    }
    /* [HttpGet("overview")]
 [Authorize(Roles = "Doctor,Head of Department")]
 public async Task<IActionResult> GetOverview()
 {
     var data = await _dashboardService.GetOverview();
     return Ok(data);
 }*/

    // ===============================
    // Get all students
    // ===============================

    /*[HttpGet("students")]
    public async Task<IActionResult> GetAllStudents()
    {
        var result = await _dashboardService.GetAllStudents();
        return Ok(result);
    }*/
    [HttpGet("students")]
    [Authorize(Roles = "Doctor,Head of Department")]
    public async Task<IActionResult> GetAllStudents()
    {
        var students = await _dashboardService.GetAllStudents();
        return Ok(students);
    }

    // ===============================
    // Student details
    // ===============================

    /*[HttpGet("students/{id}")]
    public async Task<IActionResult> GetStudentDetails(int id)
    {
        var result = await _dashboardService.GetStudentDetails(id);

        if (result == null)
            return NotFound();

        return Ok(result);
    }*/
    [HttpGet("students/{id}")]
    [Authorize(Roles = "Doctor,Head of Department")]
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
            FileId = (int)f.FileId,
            PatientName = f.PatientName,
            CreationDate = f.CreationDate.ToString("yyyy-MM-dd"),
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

    // ===============================
    // Add grade (Doctor)
    // ===============================

    [HttpPost("file/{id}/grade")]
    public async Task<IActionResult> AddGrade(long id, [FromBody] GiveGradeDto dto)
    {
        //var file = await _dbContext.PatientFiles.FindAsync(id);
        var file = await _dbContext.PatientFiles
    .FirstOrDefaultAsync(f => f.FileId == id && f.IsSubmitted);

        if (file == null)
            return NotFound(new { Message = "File not found or not submitted" });
        // if (!file.IsSubmitted)
        //  return BadRequest(new { Message = "File is not submitted yet" });

        if (file.DoctorGrade != null)
            return BadRequest(new { Message = "Grade already assigned. Use Patch to update." });


        file.DoctorGrade = dto.Grade;
        file.FeedBack = dto.Feedback;

        await _dbContext.SaveChangesAsync();

        return Ok(new
        {
            Message = "Grade added successfully",
            FileId = file.FileId,
            Grade = file.DoctorGrade,
            Feedback = file.FeedBack
        });
    }

    // ===============================
    // Update grade (Head of department)
    // ===============================

    /* [HttpPut("file/{id}/grade")]
     [Authorize(Roles = "Head of Department")]
     public async Task<IActionResult> GiveGrade(long id, [FromBody] GiveGradeDto dto)
     {
         //var file = await _dbContext.PatientFiles.FindAsync(id);
         var file = await _dbContext.PatientFiles
     .FirstOrDefaultAsync(f => f.FileId == id && f.IsSubmitted);

         if (file == null)
             return NotFound(new { Message = "File not found" });

         if (!file.IsSubmitted)
             return BadRequest(new { Message = "File is not submitted yet" });

         file.DoctorGrade = dto.Grade;

         await _dbContext.SaveChangesAsync();

         return Ok(new
         {
             Message = "Grade updated successfully",
             FileId = file.FileId,
             Grade = file.DoctorGrade
         });
     } change*/
    [HttpPatch("file/{id}/grade")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> UpdateGrade(long id, [FromBody] UpdateGradeDto dto)
    {
        var file = await _dbContext.PatientFiles
            .FirstOrDefaultAsync(f => f.FileId == id && f.IsSubmitted);

        if (file == null)
            return NotFound(new { Message = "File not found" });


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
            SubmittedDate = f.CreationDate.ToString("yyyy-MM-dd"),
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

    // ===============================
    // Full dashboard overview
    // ===============================


    /*public async Task<IActionResult> GetFullOverview()
    {
        var totalStudents = await _dbContext.Users
            .CountAsync(u => u.Role == "Student");

        var totalSupervisors = await _dbContext.Users
            .CountAsync(u => u.Role == "Doctor");

        var totalFiles = await _dbContext.PatientFiles
            .CountAsync(f => f.IsSubmitted);

        var gradedFiles = await _dbContext.PatientFiles
            .CountAsync(f => f.IsSubmitted && f.DoctorGrade != null);

        var ungradedFiles = totalFiles - gradedFiles;

        var grades = await _dbContext.PatientFiles
            .Where(f => f.IsSubmitted && f.DoctorGrade != null)
            .Select(f => f.DoctorGrade.Value)
            .ToListAsync();

         var avgGrade = grades.Any() ? grades.Average() : 0;
        

        return Ok(new
        {
            TotalStudents = totalStudents,
            TotalSupervisors = totalSupervisors,
            TotalFiles = totalFiles,
            GradedFiles = gradedFiles,
            UngradedFiles = ungradedFiles,
            AverageGrade = Math.Round(avgGrade, 2)
        });
    }*/


    /*   [HttpGet("overview-full")]
      [Authorize(Roles = "Head of Department")]
      public async Task<IActionResult> GetFullOverview()
      {
          var totalStudents = await _dbContext.Users
              .CountAsync(u => u.Role == "Student");

          var totalSupervisors = await _dbContext.Users
              .CountAsync(u => u.Role == "Doctor");

          var totalFiles = await _dbContext.PatientFiles
              .CountAsync(f => f.IsSubmitted);

          var gradedFiles = await _dbContext.PatientFiles
              .CountAsync(f => f.IsSubmitted && f.DoctorGrade != null);

          var ungradedFiles = totalFiles - gradedFiles;

          var grades = await _dbContext.PatientFiles
              .Where(f => f.IsSubmitted && f.DoctorGrade != null)
              .Select(f => f.DoctorGrade.Value)
              .ToListAsync();

          double avgGrade = grades.Any() ? grades.Average() : 0;

          return Ok(new
          {
              TotalStudents = totalStudents,
              TotalSupervisors = totalSupervisors,
              TotalFiles = totalFiles,
              GradedFiles = gradedFiles,
              UngradedFiles = ungradedFiles,
              AverageGrade = Math.Round(avgGrade, 2)
          });
      }*/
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


    // ===============================
    // Grade statistics
    // ===============================
    /*last change
    [HttpGet("files/grades-statistics")]
    [Authorize(Roles = "Head of Department")]
    public async Task<IActionResult> GetFilesGradeStatistics()
    {
        var files = await _dbContext.PatientFiles
            .Where(f => f.IsSubmitted && f.DoctorGrade != null)
            .ToListAsync();

        var totalFiles = files.Count;

        if (totalFiles == 0)
        {
            return Ok(new GradeStatisticsDto());
        }

        int passCount = files.Count(f => f.DoctorGrade >= 60);
        int failCount = files.Count(f => f.DoctorGrade < 60);

        int count90to100 = files.Count(f => f.DoctorGrade >= 90 && f.DoctorGrade <= 100);
        int count80to89 = files.Count(f => f.DoctorGrade >= 80 && f.DoctorGrade <= 89);
        int count70to79 = files.Count(f => f.DoctorGrade >= 70 && f.DoctorGrade <= 79);
        int count60to69 = files.Count(f => f.DoctorGrade >= 60 && f.DoctorGrade <= 69);
        int count0to59 = files.Count(f => f.DoctorGrade < 60);

        return Ok(new GradeStatisticsDto
         {
             TotalFiles = totalFiles,
             PassPercentage = Math.Round((double)passCount / totalFiles * 100, 2),
             FailPercentage = Math.Round((double)failCount / totalFiles * 100, 2),
             Count90to100 = count90to100,
             Count80to89 = count80to89,
             Count70to79 = count70to79,
             Count60to69 = count60to69,
             Count0to59 = count0to59
         });*/
    /* return Ok(new GradeStatisticsDto
     {
         TotalFiles = 0,
         PassPercentage = 0,
         FailPercentage = 0,
         Count90to100 = 0,
         Count80to89 = 0,
         Count70to79 = 0,
         Count60to69 = 0,
         Count0to59 = 0
     });*/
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


}



