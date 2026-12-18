using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Data.Identity;
using Sporty.Services.Groups;
using Sporty.Services.Notifications;

namespace Sporty.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class GroupsController : Controller
{
    private readonly SportyDbContext _context;
    private readonly IGroupService _groupService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notificationService;
    private readonly IGroupCheckService _groupCheckService;

    public GroupsController(
        SportyDbContext context,
        IGroupService groupService,
        UserManager<ApplicationUser> userManager,
        INotificationService notificationService,
        IGroupCheckService groupCheckService)
    {
        _context = context;
        _groupService = groupService;
        _userManager = userManager;
        _notificationService = notificationService;
        _groupCheckService = groupCheckService;
    }

    public async Task<IActionResult> Index(string? search = null, string? status = null)
    {
        var query = _context.Groups
            .Include(g => g.Sport)
            .Include(g => g.District)
            .Include(g => g.Venue)
            .Include(g => g.TimeSlot)
            .Include(g => g.Members)
            .Include(g => g.Organizer)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(g =>
                (g.Sport != null && g.Sport.SportName.ToLower().Contains(term)) ||
                (g.Venue != null && g.Venue.Address.ToLower().Contains(term)) ||
                (g.CustomLocation != null && g.CustomLocation.ToLower().Contains(term)) ||
                (g.District != null && g.District.DistrictName.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<GroupStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(g => g.Status == parsedStatus);
        }

        var groups = await query
            .OrderByDescending(g => g.StartAt)
            .ToListAsync();

        var lastLog = await _context.GroupStatusCheckLogs
            .OrderByDescending(l => l.CheckedAt)
            .FirstOrDefaultAsync();

        ViewBag.Search = search ?? string.Empty;
        ViewBag.Status = status ?? string.Empty;
        ViewBag.LastCheck = lastLog != null
            ? lastLog.CheckedAt.ToLocalTime().ToString("dd.MM.yyyy • HH:mm")
            : "Няма извършена проверка";
        return View(groups);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? search = null, string? status = null)
    {
        var group = await _context.Groups
            .Include(g => g.Sport)
            .Include(g => g.TimeSlot)
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.GroupId == id);

        if (group != null)
        {
            if(group.Status == GroupStatus.Cancelled)
            {
                TempData["Error"] = "Групата вече е отменена.";
                return RedirectToAction(nameof(Index), new { search, status });
            }
            if(group.Status == GroupStatus.Completed)
            {
                TempData["Error"] = "Групата вече е приключила и не може да бъде отменена.";
                return RedirectToAction(nameof(Index), new { search, status });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            group.Status = GroupStatus.Cancelled;

            if (group.TimeSlot != null)
            {
                group.TimeSlot.IsReserved = false;
            }

            await _context.SaveChangesAsync();
            var label = group.Sport?.SportName ?? $"Група #{group.GroupId}";

            var userIds = group.Members
                .Where(m => m.ParticipantStatus == ParticipantStatus.Registered)
                .Select(m => m.UserId)
                .Append(group.OrganizerId ?? string.Empty)
                .Distinct();
            await _context.SaveChangesAsync();

            await _notificationService.CreateForUsersAsync(userIds, "Групата е отменена", $"Група „{label}“ беше отменена.");
            await transaction.CommitAsync();
            
            TempData["Success"] = $"Група „{label}“ беше отменена.";
        }

        return RedirectToAction(nameof(Index), new { search, status });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunCheck(string? search = null, string? status = null)
    {
        var groups = await _groupCheckService.RunAsync();

        var updatedCount = groups.ConfirmedCount + groups.CancelledCount + groups.CompletedCount;

        _context.GroupStatusCheckLogs.Add(new GroupStatusCheckLog
        {
            CheckedAt = DateTime.UtcNow,
            UpdatedCount = updatedCount
        });

        await _context.SaveChangesAsync();

        TempData["Success"] = $"Проверката приключи ({DateTime.Now:dd.MM.yyyy • HH:mm}). Обновени групи: {updatedCount}.";
        return RedirectToAction(nameof(Index), new { search, status });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string reason, string? search = null, string? status = null)
    {
        if(string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Моля, въведете причина за изтриването на групата.";
            return RedirectToAction(nameof(Index), new { search, status });
        }
        var result = await _groupService.DeleteAsync(id, _userManager.GetUserId(User)!, isAdmin: true, reason: reason.Trim());
        if (!result.Succeeded)
        {
            return NotFound();
        }

        TempData["Success"] = "Групата беше изтрита.";
        return RedirectToAction(nameof(Index), new { search, status });
    }
}