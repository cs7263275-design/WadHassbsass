using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Data;
using WadHasabo.RealEstate.Models;
using WadHasabo.RealEstate.Services;

namespace WadHasabo.RealEstate.Controllers;

public class PropertiesController(
    AppDbContext db,
    PropertyService service,
    IFileStorage storage,
    UserManager<ApplicationUser> users,
    ITenantService tenant) : Controller
{
    public async Task<IActionResult> Index(
        string? q,
        string? state,
        string? city,
        ListingKind? kind,
        decimal? min,
        decimal? max,
        string? type,
        string sort = "new",
        int page = 1)
    {
        page = Math.Max(1, page);

        var query = service.Search(
            q, state, city, kind, min, max, type)
            .Where(x => x.Company == null || x.Company.IsActive);

        query = sort switch
        {
            "price" => query.OrderBy(x => x.Price),
            "price_desc" => query.OrderByDescending(x => x.Price),
            "area" => query.OrderByDescending(x => x.Area),
            _ => query.OrderByDescending(x => x.CreatedAt)
        };

        ViewBag.Page = page;
        ViewBag.Count = await query.CountAsync();

        return View(
            await query.Skip((page - 1) * 12)
                .Take(12)
                .ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var p = await db.Properties
            .Include(x => x.Company)
            .Include(x => x.Images)
            .Include(x => x.Videos)
            .Include(x => x.Agent)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (p == null)
            return NotFound();

        if (p.Company != null && !p.Company.IsActive)
        {
            var isSuperAdmin = await tenant.IsSuperAdminAsync();
            var currentCompanyId = await tenant.GetCurrentCompanyIdAsync();
            var belongsToSameCompany = currentCompanyId.HasValue && currentCompanyId.Value == p.CompanyId;

            if (!isSuperAdmin && !belongsToSameCompany)
                return NotFound();
        }

        return View(p);
    }

    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    public IActionResult Create()
    {
        return View("Form", new Property());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    public async Task<IActionResult> Create(
        [Bind("Title,Description,Type,ListingKind,Price,Currency,State,City,Neighborhood,Address,Area,Bedrooms,Bathrooms,Floors,Latitude,Longitude,VirtualTourUrl,IsFeatured")]
        Property p,
        List<IFormFile>? photos)
    {
        if (!ModelState.IsValid)
            return View("Form", p);

        var companyId = await tenant.GetCurrentCompanyIdAsync();
        var isSuperAdmin = await tenant.IsSuperAdminAsync();

        if (!isSuperAdmin && !companyId.HasValue)
            return Forbid();

        p.CompanyId = companyId;
        p.AgentId = users.GetUserId(User);

        if (!isSuperAdmin && !User.IsInRole("Admin") && !User.IsInRole("CompanyAdmin"))
            p.IsFeatured = false;

        db.Properties.Add(p);
        await db.SaveChangesAsync();

        await SaveImages(p, photos);

        await service.Log("Create", p.Id, p.AgentId);

        return RedirectToAction(
            nameof(Details),
            new { id = p.Id });
    }

    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await db.Properties.FindAsync(id);

        if (p == null)
            return NotFound();

        if (!await OwnsAsync(p))
            return Forbid();

        return View("Form", p);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Title,Description,Type,ListingKind,Price,Currency,State,City,Neighborhood,Address,Area,Bedrooms,Bathrooms,Floors,Latitude,Longitude,VirtualTourUrl,IsFeatured")]
        Property input,
        List<IFormFile>? photos)
    {
        var p = await db.Properties.FindAsync(id);

        if (p == null)
            return NotFound();

        if (!await OwnsAsync(p))
            return Forbid();

        if (!ModelState.IsValid)
            return View("Form", input);

        p.Title = input.Title;
        p.Description = input.Description;
        p.Type = input.Type;
        p.ListingKind = input.ListingKind;
        p.Price = input.Price;
        p.Currency = input.Currency;
        p.State = input.State;
        p.City = input.City;
        p.Neighborhood = input.Neighborhood;
        p.Address = input.Address;
        p.Area = input.Area;
        p.Bedrooms = input.Bedrooms;
        p.Bathrooms = input.Bathrooms;
        p.Floors = input.Floors;
        p.Latitude = input.Latitude;
        p.Longitude = input.Longitude;
        p.VirtualTourUrl = input.VirtualTourUrl;

        if (await tenant.IsSuperAdminAsync() || User.IsInRole("Admin") || User.IsInRole("CompanyAdmin"))
            p.IsFeatured = input.IsFeatured;

        p.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await SaveImages(p, photos);

        await service.Log(
            "Edit",
            id,
            users.GetUserId(User));

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await db.Properties.FindAsync(id);

        if (p == null)
            return NotFound();

        if (!await OwnsAsync(p))
            return Forbid();

        return View(p);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var p = await db.Properties.FindAsync(id);

        if (p == null)
            return NotFound();

        if (!await OwnsAsync(p))
            return Forbid();

        await service.Archive(
            id,
            users.GetUserId(User)!);

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Admin")]
    public async Task<IActionResult> Archive()
    {
        var query = db.Properties
            .IgnoreQueryFilters()
            .Where(x => x.IsDeleted);

        if (!await tenant.IsSuperAdminAsync())
        {
            var companyId = await tenant.GetCurrentCompanyIdAsync();
            if (!companyId.HasValue)
                return Forbid();

            query = query.Where(x => x.CompanyId == companyId.Value);
        }

        return View(
            await query
                .OrderByDescending(x => x.UpdatedAt)
                .ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Admin")]
    public async Task<IActionResult> Restore(int id)
    {
        var p = await db.Properties
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (p == null)
            return NotFound();

        if (!await OwnsAsync(p))
            return Forbid();

        await service.Restore(
            id,
            users.GetUserId(User)!);

        return RedirectToAction(nameof(Archive));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    public async Task<IActionResult> Upload(
        int id,
        List<IFormFile> photos)
    {
        var p = await db.Properties.FindAsync(id);

        if (p == null)
            return NotFound();

        if (!await OwnsAsync(p))
            return Forbid();

        await SaveImages(p, photos);

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    public async Task<IActionResult> RemoveImage(int id)
    {
        var image = await db.PropertyImages
            .Include(x => x.Property)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (image == null)
            return NotFound();

        if (!await OwnsAsync(image.Property))
            return Forbid();

        db.PropertyImages.Remove(image);
        await db.SaveChangesAsync();

        return RedirectToAction(
            nameof(Details),
            new { id = image.PropertyId });
    }

    // رفع فيديو جديد للعقار
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    [RequestSizeLimit(110_000_000)]
    public async Task<IActionResult> UploadVideo(
        int id,
        IFormFile? video)
    {
        var property = await db.Properties.FindAsync(id);

        if (property == null)
            return NotFound();

        if (!await OwnsAsync(property))
            return Forbid();

        if (video == null || video.Length == 0)
        {
            TempData["Error"] = "يرجى اختيار فيديو أولاً";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        try
        {
            var videoPath = await storage.SaveVideo(video);

            db.Set<PropertyVideo>().Add(new PropertyVideo
            {
                PropertyId = id,
                Url = videoPath
            });

            await db.SaveChangesAsync();

            await service.Log(
                "UploadVideo",
                id,
                users.GetUserId(User));

            TempData["Success"] = "تم رفع الفيديو بنجاح";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (EndOfStreamException)
        {
            TempData["Error"] =
                "ملف الفيديو غير صالح أو غير مكتمل";
        }

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    // حذف فيديو من معرض العقار
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
    public async Task<IActionResult> RemoveVideo(int id)
    {
        var video = await db.Set<PropertyVideo>()
            .Include(x => x.Property)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (video == null)
            return NotFound();

        if (!await OwnsAsync(video.Property))
            return Forbid();

        int propertyId = video.PropertyId;

        db.Set<PropertyVideo>().Remove(video);

        await db.SaveChangesAsync();

        await service.Log(
            "RemoveVideo",
            propertyId,
            users.GetUserId(User));

        TempData["Success"] =
            "تم حذف الفيديو من معرض العقار";

        return RedirectToAction(
            nameof(Details),
            new { id = propertyId });
    }

    // التحقق من ملكية العقار وعزل الشركات
    private async Task<bool> OwnsAsync(Property p)
    {
        if (await tenant.IsSuperAdminAsync())
            return true;

        var currentCompanyId = await tenant.GetCurrentCompanyIdAsync();
        if (!currentCompanyId.HasValue || p.CompanyId != currentCompanyId.Value)
            return false;

        if (User.IsInRole("CompanyAdmin") || User.IsInRole("Manager") || User.IsInRole("Admin"))
            return true;

        return p.AgentId == users.GetUserId(User);
    }

    // حفظ صور العقار
    private async Task SaveImages(
        Property p,
        List<IFormFile>? files)
    {
        if (files == null)
            return;

        foreach (var file in files.Take(15))
        {
            var path = await storage.SaveImage(file);

            db.PropertyImages.Add(new PropertyImage
            {
                PropertyId = p.Id,
                Path = path,
                IsPrimary = !await db.PropertyImages
                    .AnyAsync(x => x.PropertyId == p.Id),
                SortOrder = await db.PropertyImages
                    .CountAsync(x => x.PropertyId == p.Id)
            });
        }

        await db.SaveChangesAsync();
    }
}