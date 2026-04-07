// Services/INotificationService.cs
using Oralink.DTOs.Notifications;

namespace Oralink.Services
{
    public interface INotificationService
    {
       
        Task SendAsync(int studentId, string title, string description,
                       string type, long? relatedFileId = null);

        
        Task SendToAllStudentsAsync(string title, string description,
                                    string type, long? relatedFileId = null);

       
        Task<List<NotificationDto>> GetMyNotificationsAsync(int studentId);

        
        Task MarkAsReadAsync(long notificationId, int studentId);

        
        Task<int> GetUnreadCountAsync(int studentId);
    }
}