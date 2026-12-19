using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Sporty.Data.Identity;
using Sporty.Services.Groups;
using Sporty.Services.Notifications;

namespace Sporty.Web.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly INotificationService _notificationService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IGroupInvitationService _invitationService;

    public NotificationsController(INotificationService notificationService, UserManager<ApplicationUser> userManager, IGroupInvitationService invitationService) {
        _notificationService = notificationService;
        _userManager = userManager;
        _invitationService = invitationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index() {
        var userId = _userManager.GetUserId(User)!;
        var notifications = await _notificationService.ListByUserAsync(userId);
        ViewBag.UnreadCount = await _notificationService.GetUnreadCountAsync(userId);
        ViewBag.PendingInvitations = await _invitationService.ListPendingForUserAsync(userId);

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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Respond(
    int id,
    bool accept,
    CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User)!;

        var result = await _invitationService.RespondAsync(
            id,
            userId,
            accept,
            cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = accept
                ? "Поканата е приета успешно."
                : "Поканата е отказана.";
        }
        else
        {
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault();
        }

        return RedirectToAction(nameof(Index));
    }
}