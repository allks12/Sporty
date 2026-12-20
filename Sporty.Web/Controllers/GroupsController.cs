using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Data.Identity;
using Sporty.Services.Common;
using Sporty.Services.Groups;
using Sporty.Web.Models;
using Sporty.Web.Weather;

namespace Sporty.Web.Controllers;

public class GroupsController : Controller
{
    private readonly IGroupSearchService _searchService;
    private readonly IGroupService _groupService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IGeocodingService _geocodingService;
    private readonly IGroupInvitationService _invitationService;
    private readonly SportyDbContext _db;
    private readonly IWeatherService _weatherService;

    public GroupsController(
        IGroupSearchService searchService,
        IGroupService groupService,
        UserManager<ApplicationUser> userManager,
        IGeocodingService geocodingService,
        IWeatherService weatherService,
        SportyDbContext db, IGroupInvitationService invitationService)
    {
        _searchService = searchService;
        _groupService = groupService;
        _userManager = userManager;
        _geocodingService = geocodingService;
        _db = db;
        _invitationService = invitationService;
        _weatherService = weatherService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        [Bind(Prefix = "Filter")] GroupSearchFilter filter,
        CancellationToken cancellationToken)
    {
        var model = new GroupSearchViewModel
        {
            Filter = filter
        };

        var sports = await _searchService.GetSportsAsync(
            cancellationToken);

        model.Sports = sports
            .Select(sport => new SelectListItem
            {
                Value = sport.Key.ToString(),
                Text = sport.Value
            })
            .ToList();

        var districts = await _searchService.GetDistrictsAsync(
            cancellationToken);

        model.Districts = districts
            .Select(district => new SelectListItem
            {
                Value = district.Key.ToString(),
                Text = district.Value
            })
            .ToList();

        if (!ModelState.IsValid)
        {
            model.Errors = new[] { "Невалидни филтри за търсене." };
            return View(model);
        }

        var result = await _searchService.SearchAsync(
            filter, cancellationToken);

        if (result.Succeeded && result.Value is not null)
        {
            model.Result = result.Value;
        }
        else
        {
            model.Errors = result.Errors;
        }

        return View(model);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await LoadLookupsAsync(cancellationToken);
        return View(new CreateGroupInput());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateGroupInput input,
        CancellationToken cancellationToken)
    {
        var isVenue = string.Equals(input.LocationMode, "venue", StringComparison.OrdinalIgnoreCase);
        var isCustom = string.Equals(input.LocationMode, "custom", StringComparison.OrdinalIgnoreCase);

        if(!isVenue && !isCustom)
        {
            ModelState.AddModelError(nameof(input.LocationMode), "Невалиден режим на локация.");
        }

        if(isVenue && !input.TimeSlotId.HasValue)
        {
            ModelState.AddModelError(nameof(input.TimeSlotId), "Избери игрище.");
        }

        if(isCustom && string.IsNullOrWhiteSpace(input.CustomLocation))
        {
            ModelState.AddModelError(nameof(input.CustomLocation), "Въведи локация.");
        }

        if(isCustom && !input.DistrictId.HasValue)
        {
            ModelState.AddModelError(nameof(input.DistrictId), "Избери район.");
        }

        if(isCustom && !input.Date.HasValue)
        {
            ModelState.AddModelError(nameof(input.Date), "Избери дата.");
        }

        if(isCustom && !input.StartTime.HasValue)
        {
            ModelState.AddModelError(nameof(input.StartTime), "Избери начален час.");
        }

        if (ModelState.IsValid)
        {
            var result = isVenue
                ? await _groupService.CreateForTimeSlotAsync(
                    _userManager.GetUserId(User)!,
                    input.TimeSlotId.Value,
                    input.SportId!.Value,
                    input.DistrictId,
                    input.MinMembers!.Value,
                    input.MaxMembers!.Value,
                    input.RequireEvenPlayerCount,
                    cancellationToken)
                : await _groupService.CreateAsync(
                    _userManager.GetUserId(User)!, input);

            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Mine));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        await LoadLookupsAsync(cancellationToken);
        return View(input);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(int id, CancellationToken cancellationToken)
    {
        var result = await _groupService.JoinAsync(
            id, 
            _userManager.GetUserId(User)!, 
            cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = result.Value == ParticipantStatus.Waitlisted
                ? "Включен си в чакащия списък на групата"
                : "Успешно се включи в групата";
            
            return RedirectToAction(nameof(Mine));
        }

        TempData["ErrorMessage"] = result.Errors.FirstOrDefault() ?? "Неуспешно включване в групата";
        return RedirectToAction(nameof(Mine));
    }
    
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave(int id, CancellationToken cancellationToken)
    {
        var result = await _groupService.LeaveAsync(
            id,
            _userManager.GetUserId(User)!,
            cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = result.Value == ParticipantStatus.Registered
                ? "Напусна групата. Първият от чакащия списък беше преместен като участник."
                : "Успешно напусна групата.";

            return RedirectToAction(nameof(Mine));
        }

        TempData["ErrorMessage"] = result.Errors.FirstOrDefault() ?? "Неуспешно напускане на групата.";
        return RedirectToAction(nameof(Mine));
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Mine()
    {
        var userId = _userManager.GetUserId(User)!;
        var groups = await _groupService.ListForUserAsync(userId);

        ViewBag.CurrentUserId = userId;

        return View(groups);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _groupService.DeleteAsync(
            id, _userManager.GetUserId(User)!, isAdmin: false);

        return result.ErrorCode switch
        {
            ErrorCode.NotFound => NotFound(),
            ErrorCode.Forbidden => Forbid(),
            _ => RedirectToAction(nameof(Mine))
        };
    }

    private async Task LoadLookupsAsync(
        CancellationToken cancellationToken)
    {
        var sports = await _searchService.GetSportsAsync(cancellationToken);
        var districts = await _searchService.GetDistrictsAsync(cancellationToken);

        var availableSlots = await _db.TimeSlots
            .Where(t => !t.IsReserved && t.Group == null)
            .OrderBy(t => t.StartAt)
            .Select(t => new
            {
                t.TimeSlotId,
                Label = $"Игрище #{t.VenueId} — {t.StartAt:dd.MM.yyyy HH:mm}–{t.EndAt:HH:mm}"
            })
            .ToListAsync(cancellationToken);

        ViewBag.Sports = new SelectList(sports, "Key", "Value");
        ViewBag.Districts = new SelectList(districts, "Key", "Value");
        ViewBag.TimeSlots = new SelectList(availableSlots, "TimeSlotId", "Label");
    }
    
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GeocodeAddress(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Json(new { found = false });
        }

        var trimmed = query.Trim();
        var normalizedQuery =
            trimmed.Contains("софия", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("sofia", StringComparison.OrdinalIgnoreCase)
                ? trimmed
                : $"{trimmed}, София";

        var location = await _geocodingService.GetLocationAsync(normalizedQuery);
        if (location is null)
        {
            return Json(new { found = false });
        }

        return Json(new
        {
            found = true,
            latitude = location.Value.latitude,
            longitude = location.Value.longitude
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var group = await _groupService.GetByIdAsync(id);
        if (group is null)
        {
            return NotFound();
        }
        
        var venue = group.TimeSlot?.Venue ?? group.Venue;
        var startAt = group.TimeSlot?.StartAt ?? group.StartAt;

        var shouldShowWeather =
            venue?.IsOutdoors == true ||
            (venue is null && !string.IsNullOrWhiteSpace(group.CustomLocation));

        if (shouldShowWeather)
        {
            var rawAddress = group.CustomLocation?.Trim() ?? venue?.Address?.Trim();
            var district = group.District?.DistrictName?.Trim() ?? venue?.District?.DistrictName?.Trim();

            (double latitude, double longitude)? coordinates = null;

            if (!string.IsNullOrWhiteSpace(rawAddress))
            {
                var primaryQuery = rawAddress.Contains("sofia", StringComparison.OrdinalIgnoreCase) ||
                                   rawAddress.Contains("софия", StringComparison.OrdinalIgnoreCase) ||
                                   rawAddress.Contains("bulgaria", StringComparison.OrdinalIgnoreCase)
                    ? rawAddress
                    : $"{rawAddress}, Sofia";

                coordinates = await _geocodingService.GetLocationAsync(primaryQuery);

                if (coordinates is null)
                {
                    var parts = rawAddress.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    foreach (var part in parts.Skip(1))
                    {
                        if (part.Equals("Sofia", StringComparison.OrdinalIgnoreCase) ||
                            part.Equals("Bulgaria", StringComparison.OrdinalIgnoreCase) ||
                            part.Contains("District", StringComparison.OrdinalIgnoreCase) ||
                            part.Contains("Stolichna", StringComparison.OrdinalIgnoreCase) ||
                            char.IsDigit(part.FirstOrDefault()))
                        {
                            continue;
                        }

                        coordinates = await _geocodingService.GetLocationAsync($"{part}, Sofia");
                        if (coordinates is not null)
                        {
                            break;
                        }
                    }
                }
            }

            if (coordinates is null && !string.IsNullOrWhiteSpace(district))
            {
                coordinates = await _geocodingService.GetLocationAsync($"район {district}, Sofia");
            }

            var (lat, lon) = coordinates ?? (42.6977, 23.3219);
            Console.WriteLine($"WEATHER DEBUG: raw='{rawAddress}', district='{district}', coords={(coordinates is null ? "FALLBACK_SOFIA" : $"{lat},{lon}")}");

            var forecast = await _weatherService.GetForecastAsync(lat, lon, startAt);
            ViewBag.WeatherForecast = forecast;
        }

        return View(group);
    }
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Invite(
    int id,
    string? invitedEmail,
    CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User)!;
        var group = await _groupService.GetByIdAsync(id);

        if (group is null)
        {
            return NotFound();
        }

        if (group.OrganizerId != userId)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(invitedEmail))
        {
            TempData["ErrorMessage"] = "Въведи имейл.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _invitationService.InviteByEmailAsync(
            id,
            userId,
            invitedEmail,
            cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Поканата е изпратена успешно.";
        }
        else
        {
            TempData["ErrorMessage"] = result.Errors.FirstOrDefault();
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}