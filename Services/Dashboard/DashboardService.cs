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
        public async Task<DashboardOverviewDto> GetOverview()
        {
            var totalStudents = await _context.Users
                .CountAsync(u => u.Role == "Student");

            var totalFiles = await _context.PatientFiles
                .CountAsync(f => f.IsSubmitted);

            var filesGraded = await _context.PatientFiles
                .CountAsync(f => f.IsSubmitted && f.DoctorGrade != null);

            var grades = await _context.PatientFiles
                .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                .Select(f => f.DoctorGrade.Value)
                .ToListAsync();

            double avg = grades.Any() ? grades.Average() : 0;

            return new DashboardOverviewDto
            {
                TotalStudents = totalStudents,
                TotalFiles = totalFiles,
                FilesGraded = filesGraded,
                AverageGrade = Math.Round(avg, 2)
            };
        }
        //public async Task<DashboardOverviewDto> GetOverview()
        // {
        //    var totalStudents = await _context.Users
        //       .CountAsync(u => u.Role == "Student");

        ////   var totalFiles = await _context.PatientFiles
        //      .CountAsync(f => f.IsSubmitted);

        //  var filesGraded = await _context.PatientFiles
        ///     .CountAsync(f => f.IsSubmitted && f.DoctorGrade != null);

        // var averageGrade = await _context.PatientFiles
        //   .Where(f => f.IsSubmitted && f.DoctorGrade != null)
        //  .Select(f => f.DoctorGrade.Value)
        //  .DefaultIfEmpty(0)
        //  .AverageAsync();

        // return new DashboardOverviewDto
        //    {
        //       TotalStudents = totalStudents,
        //        TotalFiles = totalFiles,
        ////        FilesGraded = filesGraded,
        ////          AverageGrade = Math.Round(averageGrade, 2)
        ////       };
        //   }

        /* public async Task<DashboardOverviewDto> GetOverview()
         {
             var totalStudents = await _context.Users
                 .CountAsync(u => u.Role == "Student");

             var totalFiles = await _context.PatientFiles
                 .CountAsync(f => f.IsSubmitted);

             var filesGraded = await _context.PatientFiles
                 .CountAsync(f => f.IsSubmitted && f.DoctorGrade != null);

             var averageGrade = await _context.PatientFiles
                 .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                 .Select(f => f.DoctorGrade.Value)
                 .DefaultIfEmpty(0)
                 .AverageAsync();

             return new DashboardOverviewDto
             {
                 TotalStudents = totalStudents,
                 TotalFiles = totalFiles,
                 FilesGraded = filesGraded,
                 AverageGrade = Math.Round(averageGrade, 2)
             };
         }
        */
        //


        /*public async Task<StatisticsDto> GetStatistics()
        {
            var totalStudents = await _context.Users
                .CountAsync(u => u.Role == "Student");

            var totalSupervisors = await _context.Users
                .CountAsync(u => u.Role == "Doctor");

            var totalFiles = await _context.PatientFiles
                .CountAsync(f => f.IsSubmitted);

            var gradedFiles = await _context.PatientFiles
                .CountAsync(f => f.DoctorGrade != null && f.IsSubmitted);

            var ungradedFiles = await _context.PatientFiles
                .CountAsync(f => f.DoctorGrade == null && f.IsSubmitted);

            var averageGrade = await _context.PatientFiles
                .Where(f => f.DoctorGrade != null && f.IsSubmitted)
                .Select(f => f.DoctorGrade.Value)
                .DefaultIfEmpty(0)
                .AverageAsync();

            return new StatisticsDto
            {
                TotalStudents = totalStudents,
                TotalSupervisors = totalSupervisors,
                TotalFiles = totalFiles,
                GradedFiles = gradedFiles,
                UngradedFiles = ungradedFiles,
                AverageGrade = averageGrade
            };
        }*/


        public async Task<StatisticsDto> GetStatistics()
        {
            var totalStudents = await _context.Users
                .CountAsync(u => u.Role == "Student");

            var totalSupervisors = await _context.Users
                .CountAsync(u => u.Role == "Doctor");

            var totalDoctors = await _context.Users
                .CountAsync(u => u.Role == "Doctor");   // 👈 الجديد

            var totalFiles = await _context.PatientFiles
                .CountAsync(f => f.IsSubmitted);

            var gradedFiles = await _context.PatientFiles
                .CountAsync(f => f.IsSubmitted && f.DoctorGrade != null);

            var ungradedFiles = totalFiles - gradedFiles;

            var grades = await _context.PatientFiles
                .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                .Select(f => f.DoctorGrade.Value)
                .ToListAsync();

            double avgGrade = grades.Any() ? grades.Average() : 0;

            return new StatisticsDto
            {
                TotalStudents = totalStudents,
                TotalSupervisors = totalSupervisors,
                TotalDoctors = totalDoctors,   // 👈 هنا
                TotalFiles = totalFiles,
                GradedFiles = gradedFiles,
                UngradedFiles = ungradedFiles,
                AverageGrade = Math.Round(avgGrade, 2)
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
        // is important after Hjjaz top 5 student
        public async Task<List<StudentAverageDto>> GetTopStudents()
        {
            return await _context.PatientFiles
                .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                .GroupBy(f => new { f.StudentId, f.Student.Name })
                .Select(g => new StudentAverageDto
                {
                    StudentId = g.Key.StudentId,
                    StudentName = g.Key.Name,
                    TotalFiles = g.Count(),
                    AverageGrade = g.Average(x => x.DoctorGrade.Value)
                })
                .OrderByDescending(x => x.AverageGrade)
                .Take(5)
                .ToListAsync();
        }
        // is important after Hjjaz down 5 student
        public async Task<List<StudentAverageDto>> GetBottomStudents()
        {
            return await _context.PatientFiles
                .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                .GroupBy(f => new { f.StudentId, f.Student.Name })
                .Select(g => new StudentAverageDto
                {
                    StudentId = g.Key.StudentId,
                    StudentName = g.Key.Name,
                    TotalFiles = g.Count(),
                    AverageGrade = g.Average(x => x.DoctorGrade.Value)
                })
                .OrderBy(x => x.AverageGrade)
                .Take(5)
                .ToListAsync();
        }
        // is important after Hjjaz grade statistic
        /* public async Task<GradesStatisticsDto> GetGradesStatistics()
         {
             var files = await _context.PatientFiles
                 .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                 .ToListAsync();

             var total = files.Count;

             if (total == 0)
             {
                 return new GradesStatisticsDto();
             }

             var passed = files.Count(f => f.DoctorGrade >= 60);
             var failed = files.Count(f => f.DoctorGrade < 60);

             return new GradesStatisticsDto
             {
                 SuccessPercentage = (double)passed / total * 100,
                 FailPercentage = (double)failed / total * 100,

                 Grade90_100 = files.Count(f => f.DoctorGrade >= 90),
                 Grade80_89 = files.Count(f => f.DoctorGrade >= 80 && f.DoctorGrade < 90),
                 Grade70_79 = files.Count(f => f.DoctorGrade >= 70 && f.DoctorGrade < 80),
                 Grade60_69 = files.Count(f => f.DoctorGrade >= 60 && f.DoctorGrade < 70),
                 Grade0_59 = files.Count(f => f.DoctorGrade < 60)
             };
         }*/
        // is important after Hjjaz grade statistic
        /* public async Task<GradeStatisticsDto> GetGradesStatistics()
         {
             var files = await _context.PatientFiles
                 .Where(f => f.DoctorGrade != null)
                 .ToListAsync();

             var total = files.Count;

             if (total == 0)
                 return new GradeStatisticsDto();

             return new GradeStatisticsDto
             {
                 TotalFiles = total,

                 PassPercentage = files.Count(f => f.DoctorGrade >= 60) * 100.0 / total,
                 FailPercentage = files.Count(f => f.DoctorGrade < 60) * 100.0 / total,

                 Count90to100 = files.Count(f => f.DoctorGrade >= 90),
                 Count80to89 = files.Count(f => f.DoctorGrade >= 80 && f.DoctorGrade <= 89),
                 Count70to79 = files.Count(f => f.DoctorGrade >= 70 && f.DoctorGrade <= 79),
                 Count60to69 = files.Count(f => f.DoctorGrade >= 60 && f.DoctorGrade <= 69),
                 Count0to59 = files.Count(f => f.DoctorGrade < 60)
             };
         }*/

        public async Task<PassFailDto> GetPassFailStatistics()
        {
            var files = await _context.PatientFiles
                .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                .ToListAsync();

            var total = files.Count;

            if (total == 0)
                return new PassFailDto();

            int pass = files.Count(f => f.DoctorGrade >= 60);
            int fail = files.Count(f => f.DoctorGrade < 60);

            return new PassFailDto
            {
                TotalFiles = total,
                PassPercentage = Math.Round(pass * 100.0 / total, 2),
                FailPercentage = Math.Round(fail * 100.0 / total, 2)
            };
        }
        public async Task<GradeDistributionDto> GetGradeDistribution()
        {
            var files = await _context.PatientFiles
                .Where(f => f.IsSubmitted && f.DoctorGrade != null)
                .ToListAsync();

            return new GradeDistributionDto
            {
                Count90to100 = files.Count(f => f.DoctorGrade >= 90),
                Count80to89 = files.Count(f => f.DoctorGrade >= 80 && f.DoctorGrade <= 89),
                Count70to79 = files.Count(f => f.DoctorGrade >= 70 && f.DoctorGrade <= 79),
                Count60to69 = files.Count(f => f.DoctorGrade >= 60 && f.DoctorGrade <= 69),
                Count0to59 = files.Count(f => f.DoctorGrade < 60)
            };
        }

        public Task<GradeStatisticsDto> GetGradesStatistics()
        {
            throw new NotImplementedException();
        }


        // ** end


    }
}