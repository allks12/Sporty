using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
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
        var nowSofia = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, sofiaTimeZone).DateTime;
        var upcomingGroups = groups
            .Where(g => g.StartAt > nowSofia && g.Status is GroupStatus.Open or GroupStatus.Full or GroupStatus.Confirmed)
            .OrderBy(g => g.StartAt)
            .Take(2)
            .ToList();
        return View(upcomingGroups);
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