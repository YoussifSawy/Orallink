using Oralink.Models;

public interface IPatientFileService
{
    Task<long> Create(int studentId, PatientFile patientFile);
    Task<bool> Update(long fileId, int studentId, PatientFile patientFile);
    Task<PatientFile?> GetByStudentAndPatientName(int studentId, string patientName);
    Task<IEnumerable<PatientFile>> GetByStudentId(int studentId);
    Task<PatientFile?> GetById(long fileId, int studentId);
    Task<bool> Submit(long fileId, int studentId);
}
