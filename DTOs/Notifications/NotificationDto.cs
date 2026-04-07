// DTOs/Notifications/NotificationDto.cs
namespace Oralink.DTOs.Notifications
{
    public class NotificationDto
    {
        public long Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Type { get; set; }
        public long? RelatedFileId { get; set; }
        public int StudentId { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}