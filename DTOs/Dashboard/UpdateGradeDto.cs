/*namespace Oralink.DTOs.Dashboard
{
    public class UpdateGradeDto
    {
    }
}
*/
using Oralink.DTOs;
namespace Oralink.DTOs
{
    public class UpdateGradeDto
    {
        public int Grade { get; set; }
        public string? Feedback { get; set; }

    }
}