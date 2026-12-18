using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Web.Models;

namespace Sporty.Web.Controllers;

public class HomeController : Controller
{
    private readonly SportyDbContext _context;

    public HomeController(SportyDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

        var rawGroups = await _context.Groups
            .AsNoTracking()
            .Where(g => g.StartAt >= now &&
                        g.Status != GroupStatus.Cancelled &&
                        g.Status != GroupStatus.Completed)
            .OrderBy(g => g.StartAt)
            .Take(4)
            .Select(g => new
            {
                g.GroupId,
                SportName = g.Sport != null ? g.Sport.SportName : null,
                g.StartAt,
                EndAt = g.TimeSlot != null ? (DateTime?)g.TimeSlot.EndAt : null,
                VenueAddress = g.Venue != null ? g.Venue.Address : null,
                VenueDistrict = g.Venue != null && g.Venue.District != null ? g.Venue.District.DistrictName : null,
                GroupDistrict = g.District != null ? g.District.DistrictName : null,
                g.CustomLocation,
                g.MinMembers,
                g.MaxMembers,
                RegisteredCount = g.Members.Count(m => m.ParticipantStatus == ParticipantStatus.Registered),
                g.Status
            })
            .ToListAsync(cancellationToken);

        var upcomingGames = rawGroups.Select(g =>
        {
            var sportName = string.IsNullOrWhiteSpace(g.SportName) ? "Спорт" : g.SportName;
            var locationBase = !string.IsNullOrWhiteSpace(g.VenueAddress)
                ? g.VenueAddress
                : (!string.IsNullOrWhiteSpace(g.CustomLocation) ? g.CustomLocation : null);
            var districtName = !string.IsNullOrWhiteSpace(g.VenueDistrict)
                ? g.VenueDistrict
                : g.GroupDistrict;

            var title = !string.IsNullOrWhiteSpace(locationBase)
                ? $"{sportName} — {locationBase}"
                : sportName;

            var locationLabel = (locationBase, districtName) switch
            {
                (not null, not null) => $"{locationBase} • {districtName}",
                (not null, null) => locationBase,
                (null, not null) => districtName,
                _ => "София"
            };

            return new UpcomingGameItemViewModel
            {
                GroupId = g.GroupId,
                SportName = sportName,
                Title = title,
                StartAt = g.StartAt,
                EndAt = g.EndAt,
                LocationLabel = locationLabel,
                MinMembers = g.MinMembers,
                MaxMembers = g.MaxMembers,
                RegisteredCount = g.RegisteredCount,
                Status = g.Status
            };
        }).ToList();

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