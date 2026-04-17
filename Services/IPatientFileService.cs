using Oralink.DTOs.TreatmentSteps;
using Oralink.Models;
public interface IPatientFileService
{
    //Task<long> Create(int studentId, PatientFiles patientFile, List<string> preImageUrls, List<string> postImageUrls);

    Task<long> Create(int studentId, PatientFiles patientFile, List<string> preImageUrls, List<string> postImageUrls, CreateStepDto firstStep);
    Task<bool> Update(long fileId, int studentId, PatientFiles patientFile, List<string>? newPreImageUrls, List<string>? newPostImageUrls, List<string>? deletedPreImageUrls, List<string>? deletedPostImageUrls);
    Task<PatientFiles?> GetByStudentAndPatientName(int studentId, string patientName);
    Task<IEnumerable<PatientFiles>> GetByStudentId(int studentId);
    Task<PatientFiles?> GetById(long fileId, int studentId);
    Task<bool> Submit(long fileId, int studentId);
    Task<IEnumerable<PatientFiles>> GetSubmittedByStudentId(int studentId);
    Task<PatientFiles?> GetSubmittedById(long fileId, int studentId);

    Task<DeadlineSettings?> GetDeadlineSettings();

    //-------//
    Task<(bool success, string error, StepResponseDto? step)>
    AddTreatmentStepAsync(long fileId, int studentId, CreateStepDto dto);
    Task<List<StepResponseDto>> GetStepsAsync(long fileId);

    Task SetIsLateAsync(long fileId);
    //-------//
}