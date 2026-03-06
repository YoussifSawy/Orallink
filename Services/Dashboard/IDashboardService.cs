/*using Oralink.DTOs.Dashboard;
namespace Oralink.DTOs.Dashboard;



    public interface IDashboardService
    {
        Task<DashboardStatisticsDto> GetStatistics();
        Task<List<StudentListDto>> GetAllStudents();
        Task<StudentDetailsDto?> GetStudentDetails(int id);
        Task<List<StudentFileDto>> GetStudentFiles(int id);
        Task<List<AllFilesDto>> GetAllFiles();  // 👈 التعديل هنا
    }
*/

using Oralink.DTOs.Dashboard;

namespace Oralink.DTOs.Dashboard
{
    public interface IDashboardService
    {
        Task<StatisticsDto> GetStatistics();   // ✅ نفس الـ Service
        Task<GradeStatisticsDto> GetGradesStatistics();

        Task<List<StudentListDto>> GetAllStudents();
        Task<StudentDetailsDto?> GetStudentDetails(int id);
        Task<List<StudentFileDto>> GetStudentFiles(int id);
        Task<List<AllFilesDto>> GetAllFiles();

        Task<PassFailDto> GetPassFailStatistics();
        Task<GradeDistributionDto> GetGradeDistribution();
        Task<DashboardOverviewDto> GetOverview();

        //Task<DashboardOverviewDto> GetOverview();


    }
}