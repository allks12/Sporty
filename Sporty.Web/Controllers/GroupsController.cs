using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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

    public GroupsController(
        IGroupSearchService searchService,
        IGroupService groupService,
        UserManager<ApplicationUser> userManager,
        IGeocodingService geocodingService)
    {
        _searchService = searchService;
        _groupService = groupService;
        _userManager = userManager;
        _geocodingService = geocodingService;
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
        if (ModelState.IsValid)
        {
            var result = await _groupService.CreateAsync(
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
    [HttpGet]
    public async Task<IActionResult> Mine()
    {
        var groups = await _groupService.ListByOrganizerAsync(
            _userManager.GetUserId(User)!);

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

        ViewBag.Sports = new SelectList(sports, "Key", "Value");
        ViewBag.Districts = new SelectList(districts, "Key", "Value");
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
}