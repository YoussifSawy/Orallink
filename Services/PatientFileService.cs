using Microsoft.EntityFrameworkCore;
using Oralink.DTOs.TreatmentSteps;
using Oralink.Models;

namespace Oralink.Services
{
    public class PatientFileService : IPatientFileService
    {
        private readonly AppDbContext _db;

        public PatientFileService(AppDbContext db)
        {
            _db = db;
        }

        /* public async Task<long> Create(int studentId, PatientFiles patientFile, List<string> preImageUrls, List<string> postImageUrls,
     CreateStepDto firstStep)
         {*/

        public async Task<long> Create(int studentId, PatientFiles patientFile,
    List<string> preImageUrls, List<string> postImageUrls, CreateStepDto firstStep)
        {
            patientFile.StudentId = studentId;
            patientFile.CreationDate = DateTime.UtcNow;
            patientFile.IsSubmitted = false;
            patientFile.AiGrade = null;
            patientFile.DoctorGrade = null;
            patientFile.FeedBack = null;

            _db.PatientFiles.Add(patientFile);
            await _db.SaveChangesAsync();

            // Save Pre images
            foreach (var url in preImageUrls)
            {
                _db.PatientImages.Add(new PatientImages
                {
                    FileId = patientFile.FileId,
                    ImageUrl = url,
                    ImageType = "Pre"
                });
            }

            // Save Post images if any
            foreach (var url in postImageUrls)
            {
                _db.PatientImages.Add(new PatientImages
                {
                    FileId = patientFile.FileId,
                    ImageUrl = url,
                    ImageType = "Post"
                });
            }
            //------//
            _db.TreatmentSteps.Add(new TreatmentStep
            {
                FileId = patientFile.FileId,
                Title = firstStep.Title,
                Description = firstStep.Description,
                Date = firstStep.Date,
                Status = "pending",
                StepNumber=1,
                CreatedAt = DateTime.UtcNow
            });

            //------//


            await _db.SaveChangesAsync();
            return patientFile.FileId;
        }

        public async Task<bool> Update(long fileId, int studentId, PatientFiles patientFile, List<string>? newPreImageUrls, List<string>? newPostImageUrls, List<string>? deletedPreImageUrls, List<string>? deletedPostImageUrls)
        {
            var existing = await _db.PatientFiles
                .Include(f => f.PatientImages)
                .FirstOrDefaultAsync(f => f.FileId == fileId && f.StudentId == studentId && !f.IsSubmitted);

            if (existing == null)
                return false;

            // Update text fields
            existing.PatientName = patientFile.PatientName;
            existing.Gender = patientFile.Gender;
            existing.MaritalStatus = patientFile.MaritalStatus;
            existing.BirthDate = patientFile.BirthDate;
            existing.Occupation = patientFile.Occupation;
            existing.Address = patientFile.Address;
            existing.Phone = patientFile.Phone;
            existing.Department = patientFile.Department;
            existing.PhysicianName = patientFile.PhysicianName;
            existing.PhysicianPhone = patientFile.PhysicianPhone;
            existing.LastVisit = patientFile.LastVisit;
            existing.ReasonForVisit = patientFile.ReasonForVisit;
            existing.ChiefComplaint = patientFile.ChiefComplaint;
            existing.Onset = patientFile.Onset;
            existing.Course = patientFile.Course;
            existing.Severity = patientFile.Severity;
            existing.Distribution = patientFile.Distribution;
            existing.PrecipitatingFactors = patientFile.PrecipitatingFactors;
            existing.RelievingFactors = patientFile.RelievingFactors;
            existing.LocationAndRadiation = patientFile.LocationAndRadiation;
            existing.AssociatedSymptoms = patientFile.AssociatedSymptoms;
            existing.PreviousTreatment = patientFile.PreviousTreatment;
            existing.XRay = patientFile.XRay;
            existing.DepartmentData = patientFile.DepartmentData;
            existing.MedicalHistory = patientFile.MedicalHistory;
            existing.DentalHistory = patientFile.DentalHistory;
            //-------//
           // existing.TreatmentProcedures = patientFile.TreatmentProcedures;
           //--------//

            // ===== Handle Pre Images =====

            // 1. Delete specific Pre images
            if (deletedPreImageUrls != null && deletedPreImageUrls.Count > 0)
            {
                var toDelete = existing.PatientImages
                    .Where(i => i.ImageType == "Pre" && deletedPreImageUrls.Contains(i.ImageUrl))
                    .ToList();

                _db.PatientImages.RemoveRange(toDelete);
            }

            // 2. Add new Pre images
            if (newPreImageUrls != null && newPreImageUrls.Count > 0)
            {
                // Check total count after add won't exceed 5
                var currentPreCount = existing.PatientImages.Count(i => i.ImageType == "Pre");
                var deletedPreCount = deletedPreImageUrls?.Count ?? 0;
                var totalAfterUpdate = currentPreCount - deletedPreCount + newPreImageUrls.Count;

                if (totalAfterUpdate > 5)
                    return false; // controller will handle this

                foreach (var url in newPreImageUrls)
                {
                    _db.PatientImages.Add(new PatientImages
                    {
                        FileId = fileId,
                        ImageUrl = url,
                        ImageType = "Pre"
                    });
                }
            }

            // ===== Handle Post Images =====

            // 1. Delete specific Post images
            if (deletedPostImageUrls != null && deletedPostImageUrls.Count > 0)
            {
                var toDelete = existing.PatientImages
                    .Where(i => i.ImageType == "Post" && deletedPostImageUrls.Contains(i.ImageUrl))
                    .ToList();

                _db.PatientImages.RemoveRange(toDelete);
            }

            // 2. Add new Post images
            if (newPostImageUrls != null && newPostImageUrls.Count > 0)
            {
                // Check total count after add won't exceed 5
                var currentPostCount = existing.PatientImages.Count(i => i.ImageType == "Post");
                var deletedPostCount = deletedPostImageUrls?.Count ?? 0;
                var totalAfterUpdate = currentPostCount - deletedPostCount + newPostImageUrls.Count;

                if (totalAfterUpdate > 5)
                    return false; // controller will handle this

                foreach (var url in newPostImageUrls)
                {
                    _db.PatientImages.Add(new PatientImages
                    {
                        FileId = fileId,
                        ImageUrl = url,
                        ImageType = "Post"
                    });
                }
            }

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<PatientFiles?> GetByStudentAndPatientName(int studentId, string patientName)
        {
            return await _db.PatientFiles
                .FirstOrDefaultAsync(f => f.StudentId == studentId
                                           && f.PatientName == patientName
                                           && !f.IsSubmitted);
        }

        public async Task<IEnumerable<PatientFiles>> GetByStudentId(int studentId)
        {
            return await _db.PatientFiles
                .Where(f => f.StudentId == studentId)
                .ToListAsync();
        }

        public async Task<PatientFiles?> GetById(long fileId, int studentId)
        {
            return await _db.PatientFiles
                .Include(f => f.PatientImages)
                 .Include(f => f.TreatmentSteps) 
                .FirstOrDefaultAsync(f => f.FileId == fileId && f.StudentId == studentId);
        }

        public async Task<bool> Submit(long fileId, int studentId)
        {
            var file = await _db.PatientFiles
                .Include(f => f.PatientImages)
                .FirstOrDefaultAsync(f => f.FileId == fileId && f.StudentId == studentId && !f.IsSubmitted);

            if (file == null) return false;

            // Check at least one Post image exists
            var hasPostImage = file.PatientImages.Any(i => i.ImageType == "Post");
            if (!hasPostImage) return false;

            file.IsSubmitted = true;
            file.SubmittedDate = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return true;
        }

        // Only submitted files for a student
        public async Task<IEnumerable<PatientFiles>> GetSubmittedByStudentId(int studentId)
        {
            return await _db.PatientFiles
                .Where(f => f.StudentId == studentId && f.IsSubmitted) // ✅ only submitted
                .ToListAsync();
        }

        // Only a submitted file by ID
        public async Task<PatientFiles?> GetSubmittedById(long fileId, int studentId)
        {
            return await _db.PatientFiles
                .FirstOrDefaultAsync(f => f.FileId == fileId && f.StudentId == studentId && f.IsSubmitted);
        }

        public async Task<DeadlineSettings?> GetDeadlineSettings()
        {
            return await _db.DeadlineSettings.FirstOrDefaultAsync();
        }
        //-----//
        public async Task<(bool success, string error, StepResponseDto? step)> AddTreatmentStepAsync(long fileId, int studentId, CreateStepDto dto)
        {
            
            var file = await _db.PatientFiles
                .Include(f => f.TreatmentSteps)
                .FirstOrDefaultAsync(f => f.FileId == fileId
                                       && f.StudentId == studentId
                                       && !f.IsSubmitted);

            if (file == null)
                return (false, "File not found or already submitted", null);

           
            var lastStep = file.TreatmentSteps
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefault();

            
            if (lastStep != null && lastStep.Status == "pending")
                return (false,
                    "Cannot add a new step while the current step is still pending. Wait for supervisor approval.",
                    null);


            var approvedCount = file.TreatmentSteps
    .Count(s => s.Status == "approved");

            var newStep = new TreatmentStep
            {
                FileId = fileId,
                Title = dto.Title,
                Description = dto.Description,
                Date = dto.Date,
                Status = "pending",
                StepNumber = approvedCount + 1, // ✅ use the variable you calculated
                CreatedAt = DateTime.UtcNow
            };

            _db.TreatmentSteps.Add(newStep);
            await _db.SaveChangesAsync();

            return (true, "", new StepResponseDto
            {
                Id = newStep.Id,
                FileId = newStep.FileId,
                Title = newStep.Title,
                Description = newStep.Description,
                Date = newStep.Date,
                Status = newStep.Status,
                StepNumber = newStep.StepNumber, // ✅ was null before
                CreatedAt = newStep.CreatedAt
            });
        }
        //------//
        public async Task<List<StepResponseDto>> GetStepsAsync(long fileId)
        {
            return await _db.TreatmentSteps
                .Where(s => s.FileId == fileId)
                .OrderBy(s => s.CreatedAt)
                .Select(s => new StepResponseDto
                {
                    Id = s.Id,
                    FileId = s.FileId,
                    Title = s.Title,
                    Description = s.Description,
                    Date = s.Date,
                    Status = s.Status,
                    RejectionReason = s.RejectionReason,
                    StepNumber = s.StepNumber,
                    SupervisorName = s.SupervisorName, // ✅ add this
                    CreatedAt = s.CreatedAt
                })
                .ToListAsync();
        }

        public async Task SetIsLateAsync(long fileId)
        {
            var file = await _db.PatientFiles
                .FirstOrDefaultAsync(f => f.FileId == fileId);

            if (file != null)
            {
                file.IsLate = true;
                await _db.SaveChangesAsync();
            }
        }
    }
}