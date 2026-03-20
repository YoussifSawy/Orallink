using Microsoft.EntityFrameworkCore;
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

        public async Task<long> Create(int studentId, PatientFiles patientFile, List<string> preImageUrls, List<string> postImageUrls)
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

            await _db.SaveChangesAsync();
            return patientFile.FileId;
        }

        public async Task<bool> Update(long fileId, int studentId, PatientFiles patientFile, List<string>? preImageUrls, List<string>? postImageUrls, bool deletePreImages, bool deletePostImages)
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
            existing.TreatmentProcedures = patientFile.TreatmentProcedures;

            // ===== Handle Pre Images =====
            var oldPreImages = existing.PatientImages.Where(i => i.ImageType == "Pre").ToList();

            if (preImageUrls != null && preImageUrls.Count > 0)
            {
                // Delete old Pre images from DB
                _db.PatientImages.RemoveRange(oldPreImages);

                // Save new Pre images
                foreach (var url in preImageUrls)
                {
                    _db.PatientImages.Add(new PatientImages
                    {
                        FileId = fileId,
                        ImageUrl = url,
                        ImageType = "Pre"
                    });
                }
            }
            else if (deletePreImages)
            {
                // Student cleared Pre images → delete from DB
                _db.PatientImages.RemoveRange(oldPreImages);
            }

            // ===== Handle Post Images =====
            var oldPostImages = existing.PatientImages.Where(i => i.ImageType == "Post").ToList();

            if (postImageUrls != null && postImageUrls.Count > 0)
            {
                // Delete old Post images from DB
                _db.PatientImages.RemoveRange(oldPostImages);

                // Save new Post images
                foreach (var url in postImageUrls)
                {
                    _db.PatientImages.Add(new PatientImages
                    {
                        FileId = fileId,
                        ImageUrl = url,
                        ImageType = "Post"
                    });
                }
            }
            else if (deletePostImages)
            {
                // Student cleared Post images → delete from DB
                _db.PatientImages.RemoveRange(oldPostImages);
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

    }
}