using Oralink.DTOs.Dashboard;

namespace Oralink.Services;




public interface IDashboardService
{
    Task<DashboardStatisticsDto> GetStatistics();
    Task<List<StudentListDto>> GetAllStudents();
    Task<StudentDetailsDto?> GetStudentDetails(int id);
    Task<List<StudentFileDto>> GetStudentFiles(int id);
    Task<List<AllFilesDto>> GetAllFiles();  // 👈 التعديل هنا
}