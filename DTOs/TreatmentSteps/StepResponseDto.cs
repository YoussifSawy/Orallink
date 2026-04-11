// DTOs/TreatmentSteps/StepResponseDto.cs
namespace Oralink.DTOs.TreatmentSteps
{
    public class StepResponseDto
    {
        public long Id { get; set; }
        public long FileId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateOnly Date { get; set; }
        public string Status { get; set; }
        public string? RejectionReason { get; set; }
        public int? StepNumber { get; set; }
        public string? SupervisorName { get; set; } // ✅ make sure this exists
        public DateTime CreatedAt { get; set; }
    }
}