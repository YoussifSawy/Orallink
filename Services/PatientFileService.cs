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

        public async Task<long> Create(int studentId, PatientFiles patientFile)
        {
            patientFile.StudentId = studentId;
            patientFile.CreationDate = DateTime.UtcNow;
            patientFile.IsSubmitted = false;
            patientFile.AiGrade = null;
            patientFile.DoctorGrade = null;
            patientFile.FeedBack = null;

            _db.PatientFiles.Add(patientFile);
            await _db.SaveChangesAsync();

            return patientFile.FileId;
        }

        public async Task<bool> Update(long fileId, int studentId, PatientFiles patientFile)
        {
            var existing = await _db.PatientFiles
                .FirstOrDefaultAsync(f => f.FileId == fileId && f.StudentId == studentId && !f.IsSubmitted);

            if (existing == null)
                return false;

            // Update fields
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
            existing.PrePatientImage = patientFile.PrePatientImage ?? existing.PrePatientImage;
            existing.PostPatientImage = patientFile.PostPatientImage;
            existing.XRay = patientFile.XRay;
            existing.DepartmentData = patientFile.DepartmentData;
            existing.MedicalHistory = patientFile.MedicalHistory;
            existing.DentalHistory = patientFile.DentalHistory;
            existing.TreatmentProcedures = patientFile.TreatmentProcedures;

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
                .FirstOrDefaultAsync(f => f.FileId == fileId && f.StudentId == studentId);
        }

        public async Task<bool> Submit(long fileId, int studentId)
        {
            var file = await _db.PatientFiles
                .FirstOrDefaultAsync(f => f.FileId == fileId && f.StudentId == studentId && !f.IsSubmitted);

            if (file == null) return false;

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