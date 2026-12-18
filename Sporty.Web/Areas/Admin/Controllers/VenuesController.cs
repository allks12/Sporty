using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;
using Sporty.Data.Identity;

namespace Sporty.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class VenuesController : Controller
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly Dictionary<string, string> MimeToExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/jpg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };
    private const long MaxImageBytes = 5 * 1024 * 1024;

    private readonly SportyDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly IHttpClientFactory _httpClientFactory;

    public VenuesController(
        SportyDbContext context,
        IWebHostEnvironment environment,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _environment = environment;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IActionResult> Index()
    {
        var venues = await _context.Venues
            .Include(v => v.Sport)
            .Include(v => v.District)
            .Include(v => v.Photos)
            .OrderBy(v => v.VenueId)
            .ToListAsync();

        return View(venues);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateDropdownsAsync();
        return View(new Venue { IsOutdoors = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Venue venue)
    {
        ModelState.Remove(nameof(Venue.Sport));
        ModelState.Remove(nameof(Venue.District));
        ModelState.Remove(nameof(Venue.TimeSlots));
        ModelState.Remove(nameof(Venue.Photos));

        if (ModelState.IsValid)
        {
            _context.Venues.Add(venue);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdownsAsync(venue.SportId, venue.DistrictId);
        return View(venue);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var venue = await _context.Venues.FindAsync(id);
        if (venue == null) return NotFound();

        await PopulateDropdownsAsync(venue.SportId, venue.DistrictId);
        return View(venue);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Venue venue)
    {
        if (id != venue.VenueId) return NotFound();

        ModelState.Remove(nameof(Venue.Sport));
        ModelState.Remove(nameof(Venue.District));
        ModelState.Remove(nameof(Venue.TimeSlots));
        ModelState.Remove(nameof(Venue.Photos));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(venue);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Venues.AnyAsync(e => e.VenueId == venue.VenueId))
                    return NotFound();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdownsAsync(venue.SportId, venue.DistrictId);
        return View(venue);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var venue = await _context.Venues
            .Include(v => v.Photos)
            .FirstOrDefaultAsync(v => v.VenueId == id);

        if (venue != null)
        {
            foreach (var photo in venue.Photos)
            {
                DeleteLocalImageFile(photo.ImageUrl);
            }

            _context.Venues.Remove(venue);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPhoto(int venueId, IFormFile? imageFile, string? imageUrl, CancellationToken cancellationToken)
    {
        var venueExists = await _context.Venues.AnyAsync(v => v.VenueId == venueId, cancellationToken);
        if (!venueExists)
            return NotFound();

        string? storedPath;

        if (imageFile is { Length: > 0 })
        {
            if (imageFile.Length > MaxImageBytes)
            {
                TempData["Error"] = "Снимката не може да надвишава 5 MB.";
                return RedirectToAction(nameof(Index));
            }

            var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
            {
                TempData["Error"] = "Разрешени са само JPG, PNG и WEBP файлове.";
                return RedirectToAction(nameof(Index));
            }

            var folderPath = GetVenuesUploadFolder();
            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(folderPath, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await imageFile.CopyToAsync(stream, cancellationToken);

            storedPath = $"/uploads/venues/{fileName}";
        }
        else
        {
            var trimmedUrl = imageUrl?.Trim();
            if (string.IsNullOrWhiteSpace(trimmedUrl) ||
                !Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var parsedUri) ||
                (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps))
            {
                TempData["Error"] = "Изберете файл или въведете валиден http:// или https:// линк.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                storedPath = await DownloadAndSaveImageAsync(parsedUri, cancellationToken);
            }
            catch (Exception)
            {
                TempData["Error"] = "Неуспешно изтегляне или запазване на снимката от посочения линк.";
                return RedirectToAction(nameof(Index));
            }
        }

        _context.VenuePhotos.Add(new VenuePhoto
        {
            VenueId = venueId,
            ImageUrl = storedPath,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(cancellationToken);

        TempData["Success"] = "Снимката беше запазена успешно.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePhoto(int photoId)
    {
        var photo = await _context.VenuePhotos.FindAsync(photoId);
        if (photo != null)
        {
            DeleteLocalImageFile(photo.ImageUrl);
            _context.VenuePhotos.Remove(photo);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Снимката беше премахната.";
        }

        return RedirectToAction(nameof(Index));
    }

    private string GetVenuesUploadFolder()
    {
        var webRoot = _environment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
        {
            webRoot = Path.Combine(_environment.ContentRootPath, "wwwroot");
        }

        var folder = Path.Combine(webRoot, "uploads", "venues");
        Directory.CreateDirectory(folder);
        return folder;
    }

    private async Task<string> DownloadAndSaveImageAsync(Uri uri, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(15);

        using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var contentLength = response.Content.Headers.ContentLength;
        if (contentLength.HasValue && contentLength.Value > MaxImageBytes)
        {
            throw new InvalidOperationException("Image too large.");
        }

        var mediaType = response.Content.Headers.ContentType?.MediaType;
        var uriExt = Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();

        string? ext = null;
        if (!string.IsNullOrWhiteSpace(mediaType) && MimeToExtension.TryGetValue(mediaType, out var mimeExt))
        {
            ext = mimeExt;
        }
        else if (AllowedExtensions.Contains(uriExt))
        {
            ext = uriExt == ".jpeg" ? ".jpg" : uriExt;
        }

        if (ext is null)
        {
            throw new InvalidOperationException("Unsupported image format.");
        }

        var folderPath = GetVenuesUploadFolder();
        var fileName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(folderPath, fileName);

        await using var sourceStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var fileStream = new FileStream(fullPath, FileMode.Create);

        var buffer = new byte[81920];
        long totalRead = 0;
        int bytesRead;
        while ((bytesRead = await sourceStream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            totalRead += bytesRead;
            if (totalRead > MaxImageBytes)
            {
                fileStream.Close();
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
                throw new InvalidOperationException("Image exceeds maximum allowed size.");
            }

            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        return $"/uploads/venues/{fileName}";
    }

    private void DeleteLocalImageFile(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            return;

        const string prefix = "/uploads/venues/";
        if (!imageUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return;

        var fileName = Path.GetFileName(imageUrl[prefix.Length..]);
        if (string.IsNullOrWhiteSpace(fileName))
            return;

        var fullPath = Path.Combine(GetVenuesUploadFolder(), fileName);
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    private async Task PopulateDropdownsAsync(int? selectedSportId = null, int? selectedDistrictId = null)
    {
        var sports = await _context.Sports.OrderBy(s => s.SportName).ToListAsync();
        var districts = await _context.Districts.OrderBy(d => d.DistrictName).ToListAsync();

        ViewBag.Sports = new SelectList(sports, nameof(Sport.SportId), nameof(Sport.SportName), selectedSportId);
        ViewBag.Districts = new SelectList(districts, nameof(District.DistrictId), nameof(District.DistrictName), selectedDistrictId);
    }
}
