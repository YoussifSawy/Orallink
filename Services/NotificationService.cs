// Services/NotificationService.cs
using Microsoft.EntityFrameworkCore;
using Oralink.DTOs.Notifications;
using Oralink.Models;

namespace Oralink.Services
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _db;

        public NotificationService(AppDbContext db)
        {
            _db = db;
        }

        public async Task SendAsync(int studentId, string title,
            string description, string type, long? relatedFileId = null)
        {
            var notification = new Notification
            {
                StudentId = studentId,
                Title = title,
                Description = description,
                Type = type,
                RelatedFileId = relatedFileId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _db.Notifications.Add(notification);
            await _db.SaveChangesAsync();
        }

        public async Task SendToAllStudentsAsync(string title,
            string description, string type, long? relatedFileId = null)
        {
            // بنجيب كل الطلاب
            var studentIds = await _db.Users
                .Where(u => u.Role == "Student")
                .Select(u => u.Id)
                .ToListAsync();

            var notifications = studentIds.Select(id => new Notification
            {
                StudentId = id,
                Title = title,
                Description = description,
                Type = type,
                RelatedFileId = relatedFileId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            }).ToList();

            _db.Notifications.AddRange(notifications);
            await _db.SaveChangesAsync();
        }

        public async Task<List<NotificationDto>> GetMyNotificationsAsync(int studentId)
        {
            return await _db.Notifications
                .Where(n => n.StudentId == studentId)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    Title = n.Title,
                    Description = n.Description,
                    Type = n.Type,
                    RelatedFileId = n.RelatedFileId,
                    StudentId = n.StudentId,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt
                })
                .ToListAsync();
        }

        public async Task MarkAsReadAsync(long notificationId, int studentId)
        {
            var notification = await _db.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId
                                       && n.StudentId == studentId);

            if (notification == null) return;

            notification.IsRead = true;
            await _db.SaveChangesAsync();
        }

        public async Task<int> GetUnreadCountAsync(int studentId)
        {
            return await _db.Notifications
                .CountAsync(n => n.StudentId == studentId && !n.IsRead);
        }
    }
}