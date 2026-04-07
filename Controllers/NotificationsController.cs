// Controllers/NotificationsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oralink.Services;
using System.Security.Claims;

namespace Oralink.Controllers
{
    [ApiController]
    [Route("api/notifications")]
    [Authorize(Roles = "Student")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

      
        [HttpGet]
        public async Task<IActionResult> GetMyNotifications()
        {
            var studentId = int.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var notifications = await _notificationService
                .GetMyNotificationsAsync(studentId);

            return Ok(notifications);
        }

        
        [HttpPatch("{id}/mark-as-read")]
        public async Task<IActionResult> MarkAsRead(long id)
        {
            var studentId = int.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!);


            await _notificationService.MarkAsReadAsync(id, studentId);

            return Ok(new { Message = "Marked as read" });
        }

       
        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var studentId = int.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!);


            var count = await _notificationService.GetUnreadCountAsync(studentId);

            return Ok(new { UnreadCount = count });
        }
    }
}