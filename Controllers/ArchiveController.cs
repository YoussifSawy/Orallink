using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oralink.Services;

namespace Oralink.Controllers
{
    [ApiController]
    [Route("api/archive")]
    [Authorize(Roles = "Head of Department")]
    public class ArchiveController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public ArchiveController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }


        [HttpGet]
        public async Task<IActionResult> GetAllArchived()
        {
            var files = await _db.ArchivedFiles
                .OrderByDescending(f => f.ArchivedAt)
                .Select(f => new
                {
                    f.Id,
                    f.OriginalFileId,
                    f.StudentId,
                    f.StudentName,
                    f.StudentEmail,
                    f.PatientName,
                    f.Phone,        
                    f.Department,
                    f.DoctorGrade,
                    f.GradedBy,
                    f.IsSubmitted,
                    f.IsLate,
                    f.CreationDate,
                    f.SubmittedDate,
                    f.ArchivedAt
                })
                .ToListAsync();

            return Ok(files);
        }


        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetArchivedFileById(long id)
        {
            var file = await _db.ArchivedFiles
                .FirstOrDefaultAsync(f => f.Id == id);

            if (file == null)
                return NotFound(new { Message = "Archived file not found." });


            var preImages = string.IsNullOrEmpty(file.PrePatientImages)
                ? new List<string>()
                : System.Text.Json.JsonSerializer
                    .Deserialize<List<string>>(file.PrePatientImages);

            var postImages = string.IsNullOrEmpty(file.PostPatientImages)
                ? new List<string>()
                : System.Text.Json.JsonSerializer
                    .Deserialize<List<string>>(file.PostPatientImages);

            return Ok(new
            {
                file.Id,
                file.OriginalFileId,
                file.StudentId,
                file.StudentName,
                file.StudentEmail,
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
                file.DepartmentData,
                file.MedicalHistory,
                file.DentalHistory,
                file.XRay,
                PrePatientImages = preImages,
                PostPatientImages = postImages,
                file.AiGrade,
                file.DoctorGrade,
                file.FeedBack,
                file.GradedBy,
                file.IsSubmitted,
                file.IsLate,
                file.CreationDate,
                file.SubmittedDate,
                file.ArchivedAt
            });
        }

  
        [HttpGet("statistics")]
        public async Task<IActionResult> GetArchiveStatistics()
        {
            var files = await _db.ArchivedFiles.ToListAsync();

            var total = files.Count;
            var submitted = files.Count(f => f.IsSubmitted);
            var graded = files.Count(f => f.DoctorGrade != null);
            var late = files.Count(f => f.IsLate);
            var avgGrade = graded > 0
                ? Math.Round(files.Where(f => f.DoctorGrade != null)
                    .Average(f => f.DoctorGrade!.Value), 2)
                : 0;

         
            var uniqueStudents = files.Select(f => f.StudentId).Distinct().Count();

            return Ok(new
            {
                TotalArchivedFiles = total,
                SubmittedFiles = submitted,
                GradedFiles = graded,
                LateFiles = late,
                AverageGrade = avgGrade,
                UniqueStudents = uniqueStudents,
            });
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteArchivedFile(long id)
        {
            var file = await _db.ArchivedFiles
                .FirstOrDefaultAsync(f => f.Id == id);

            if (file == null)
                return NotFound(new { Message = "Archived file not found." });

           
            if (!string.IsNullOrEmpty(file.PrePatientImages))
            {
                var preUrls = System.Text.Json.JsonSerializer
                    .Deserialize<List<string>>(file.PrePatientImages) ?? new List<string>();
                foreach (var url in preUrls)
                    DeleteImageFromServer(url);
            }

            if (!string.IsNullOrEmpty(file.PostPatientImages))
            {
                var postUrls = System.Text.Json.JsonSerializer
                    .Deserialize<List<string>>(file.PostPatientImages) ?? new List<string>();
                foreach (var url in postUrls)
                    DeleteImageFromServer(url);
            }

            if (!string.IsNullOrEmpty(file.XRay))
                DeleteImageFromServer(file.XRay);

           
            _db.ArchivedFiles.Remove(file);
            await _db.SaveChangesAsync();

            return Ok(new { Message = "Archived file deleted successfully." });
        }

        
        private void DeleteImageFromServer(string? imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl)) return;

            try
            {
                var fileName = Path.GetFileName(new Uri(imageUrl).LocalPath);
                var webRoot = _env.WebRootPath
                    ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var fullPath = Path.Combine(webRoot, "Images", fileName);

                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
            }
            catch { }
        }
    }
}