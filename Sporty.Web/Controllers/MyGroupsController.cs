using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Sporty.Data.Identity;
using Sporty.Services.Groups;

namespace Sporty.Web.Controllers;

[Authorize]
public class MyGroupsController : Controller
{
    private readonly IGroupService _groupService;
    private readonly UserManager<ApplicationUser> _userManager;

    public MyGroupsController(
        IGroupService groupService,
        UserManager<ApplicationUser> userManager)
    {
        _groupService = groupService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if(userId is null)
        {
            return Challenge();
        }
        var groups = await _groupService.ListForUserAsync(userId);
        ViewBag.CurrentUserId = userId;

        return View(groups);
    }
}