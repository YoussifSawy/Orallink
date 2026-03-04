using Microsoft.EntityFrameworkCore;
using Oralink.DTOs;
using Oralink.DTOs.Dashboard;
using Oralink.Models;

namespace Oralink.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _context;

        public DashboardService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardStatisticsDto> GetStatistics()
        {
            var totalStudents = await _context.Users
                .CountAsync(u => u.Role == "Student");

            var totalFiles = await _context.PatientFiles.CountAsync();

            var filesGraded = await _context.PatientFiles
                .CountAsync(f => f.DoctorGrade != null);

            var avg = await _context.PatientFiles
                .Where(f => f.DoctorGrade.HasValue)
                .AverageAsync(f => f.DoctorGrade.Value);

            return new DashboardStatisticsDto
            {
                TotalStudents = totalStudents,
                TotalFiles = totalFiles,
                FilesGraded = filesGraded,
                AverageGrade = Math.Round(avg, 2)
            };
        }

        public async Task<List<StudentListDto>> GetAllStudents()
        {
            return await _context.Users
                .Where(u => u.Role == "Student")
                .Select(u => new StudentListDto
                {
                    Id = u.Id,
                    Name = u.Name,
                    Email = u.Email,
                    SubmittedFiles = u.PatientFiles.Count()
                })
                .ToListAsync();
        }

        public async Task<StudentDetailsDto?> GetStudentDetails(int id)
        {
            var student = await _context.Users
                .Include(u => u.PatientFiles)
                .FirstOrDefaultAsync(u => u.Id == id && u.Role == "Student");

            if (student == null) return null;

            var gradedFiles = student.PatientFiles
                .Where(f => f.DoctorGrade != null)
                .ToList();

             var numericGrades = gradedFiles
            .Where(f => f.DoctorGrade.HasValue)
             .Select(f => f.DoctorGrade.Value)
             .ToList();

            var avg = numericGrades.Any()
                ? numericGrades.Average()
                : 0;

            return new StudentDetailsDto
            {
                Name = student.Name,
                Email = student.Email,
                TotalFiles = student.PatientFiles.Count,
                TotalGradedFiles = gradedFiles.Count,
                AverageGrade = Math.Round(avg, 2)
            };
        }

       /* public async Task<List<StudentFileDto>> GetStudentFiles(int id)
        {
            return await _context.PatientFiles
                .Where(f => f.StudentId == id)
                .Select(f => new StudentFileDto
                {
                    FileId = (int)f.FileId,
                    PatientName = f.PatientName,
                    CreationDate = f.CreationDate.Date,
                    Grade = f.DoctorGrade
                })
                .ToListAsync()
        }*/
        public async Task<List<StudentFileDto>> GetStudentFiles(int id)
        {
            var files = await _context.PatientFiles
                .Where(f => f.StudentId == id)
                .ToListAsync();

            return files.Select(f => new StudentFileDto
            {
                FileId = (int)f.FileId,
                PatientName = f.PatientName,

                CreationDate = f.CreationDate.ToString("yyyy-MM-dd"),

                //Graded = !string.IsNullOrEmpty(f.DoctorGrade),   // 👈 بدل HasValue
                Graded = f.DoctorGrade.HasValue,

                Grade = f.DoctorGrade
            }).ToList();
        }
        // This about end point is related to  GetAllFiles()
        public async Task<List<AllFilesDto>> GetAllFiles()
        {
            return await _context.PatientFiles
                .Include(f => f.Student)
                .Select(f => new AllFilesDto
                {
                    FileId = (int)f.FileId,
                    StudentName = f.Student.Name,
                    PatientName = f.PatientName,
                    SubmittedDate = f.CreationDate.ToString("yyyy-MM-dd"),
                    Grade = f.DoctorGrade
                })
                .ToListAsync();
        }
    }
}