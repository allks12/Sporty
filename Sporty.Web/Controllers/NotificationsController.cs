using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Sporty.Data.Identity;
using Sporty.Services.Notifications;

namespace Sporty.Web.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly INotificationService _notificationService;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationsController(INotificationService notificationService, UserManager<ApplicationUser> userManager) {
        _notificationService = notificationService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index() {
        var userId = _userManager.GetUserId(User)!;
        var notifications = await _notificationService.ListByUserAsync(userId);
        ViewBag.UnreadCount = await _notificationService.GetUnreadCountAsync(userId);

        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id) {
        var userId = _userManager.GetUserId(User)!;
        var result = await _notificationService.MarkAsReadAsync(id, userId);
        if(!result) {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }
}