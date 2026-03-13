using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Oralink.Models;
using Oralink.DTOs.Supervisor;
using Oralink.DTOs.Supervisor.Oralink.DTOs.Supervisor;
using Oralink.Services;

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
                        .Count(f => f.StudentId == s.Id)
                })
                .ToListAsync();

            return Ok(students);
        }
   

[HttpGet("students/student-card")]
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
    }
}
}