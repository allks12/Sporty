using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Web.Models;
using Sporty.Data.Entities;
using Sporty.Services.Groups;

namespace Sporty.Web.Controllers;

public class HomeController : Controller
{
    private readonly IGroupService _groupService;
    public HomeController(IGroupService groupService)
    {
        _groupService = groupService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var groups = await _groupService.ListAllAsync();

        var sofiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");
        var nowSofia = TimeZoneInfo.ConvertTime(
            DateTimeOffset.UtcNow, sofiaTimeZone).DateTime;

        var upcomingGames = groups
            .Where(g => (g.TimeSlot?.StartAt ?? g.StartAt) > nowSofia &&
                        (g.Status is GroupStatus.Open or GroupStatus.Full or GroupStatus.Confirmed))
            .OrderBy(g => g.TimeSlot?.StartAt ?? g.StartAt)
            .Take(4)
            .Select(g =>
            {
                var venue = g.TimeSlot?.Venue ?? g.Venue;
                var startAt = g.TimeSlot?.StartAt ?? g.StartAt;
                var endAt = g.TimeSlot?.EndAt;

                var registeredCount = g.Members.Count(
                    m => m.ParticipantStatus == ParticipantStatus.Registered);

                var sportName = g.Sport?.SportName ?? "Спорт";
                var locationBase = !string.IsNullOrWhiteSpace(g.CustomLocation)
                    ? g.CustomLocation
                    : venue?.Address;

                var district = g.District?.DistrictName
                    ?? venue?.District?.DistrictName;

                var locationLabel = (locationBase, district) switch
                {
                    (not null, not null) => $"{locationBase} • {district}",
                    (not null, null) => locationBase,
                    (null, not null) => district,
                    _ => "София"
                };

                var title = !string.IsNullOrWhiteSpace(locationBase)
                    ? $"{sportName} — {locationBase}"
                    : sportName;

                return new UpcomingGameItemViewModel
                {
                    GroupId = g.GroupId,
                    SportName = sportName,
                    Title = title,
                    StartAt = startAt,
                    EndAt = endAt,
                    LocationLabel = locationLabel,
                    MinMembers = g.MinMembers,
                    MaxMembers = g.MaxMembers,
                    RegisteredCount = registeredCount,
                    Status = g.Status
                };
            })
            .ToList();

        return View(new HomeIndexViewModel
        {
            UpcomingGames = upcomingGames
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

public class HomeIndexViewModel
{
    public IReadOnlyList<UpcomingGameItemViewModel> UpcomingGames { get; set; } = Array.Empty<UpcomingGameItemViewModel>();
}

public class UpcomingGameItemViewModel
{
    public int GroupId { get; set; }
    public string SportName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public string LocationLabel { get; set; } = string.Empty;
    public int? MinMembers { get; set; }
    public int MaxMembers { get; set; }
    public int RegisteredCount { get; set; }
    public GroupStatus Status { get; set; }

    public bool IsFull => Status == GroupStatus.Full || (MaxMembers > 0 && RegisteredCount >= MaxMembers);

    public string StatusText => Status switch
    {
        GroupStatus.Confirmed => "Потвърдена",
        GroupStatus.Full => "Пълна",
        GroupStatus.Cancelled => "Отменена",
        GroupStatus.Completed => "Приключила",
        _ when IsFull => "Пълна",
        _ => "Отворена"
    };
}