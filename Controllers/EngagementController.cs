using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Data;
using WadHasabo.RealEstate.Models;

namespace WadHasabo.RealEstate.Controllers;

[Authorize]
public class EngagementController(
    AppDbContext db,
    UserManager<ApplicationUser> users) : Controller
{
    // =====================================
    // Add / Remove Favorite
    // =====================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Favorite(int id)
    {
        if (!await db.Properties.AnyAsync(p => p.Id == id))
            return NotFound();

        var userId = users.GetUserId(User)!;

        var existing = await db.Favorites
            .FirstOrDefaultAsync(f =>
                f.PropertyId == id &&
                f.UserId == userId);

        if (existing == null)
        {
            db.Favorites.Add(new Favorite
            {
                PropertyId = id,
                UserId = userId
            });
        }
        else
        {
            db.Favorites.Remove(existing);
        }

        await db.SaveChangesAsync();

        return RedirectToAction(
            "Details",
            "Properties",
            new { id });
    }

    // =====================================
    // My Favorites
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Favorites()
    {
        var userId = users.GetUserId(User)!;

        var favorites = await db.Favorites
            .Include(f => f.Property)
            .ThenInclude(p => p.Images)
            .Where(f =>
                f.UserId == userId &&
                !f.Property.IsDeleted)
            .ToListAsync();

        return View(favorites);
    }

    // =====================================
    // Send Inquiry + Notify Agent
    // =====================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Inquiry(
        int id,
        [FromForm] string message)
    {
        var property = await db.Properties
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (property == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(message) ||
            message.Length > 2000)
        {
            return BadRequest("نص الاستفسار غير صالح");
        }

        var userId = users.GetUserId(User)!;

        db.Inquiries.Add(new Inquiry
        {
            PropertyId = id,
            UserId = userId,
            Message = message.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        // Notify assigned agent
        if (!string.IsNullOrWhiteSpace(property.AgentId))
        {
            db.Notifications.Add(new Notification
            {
                UserId = property.AgentId,
                Text = $"وصل استفسار جديد عن العقار {property.Reference}",
                Read = false,
                CreatedAt = DateTime.UtcNow
            });
        }

        // Save inquiry and notification together
        await db.SaveChangesAsync();

        TempData["Success"] = "تم إرسال الاستفسار بنجاح";

        return RedirectToAction(
            "Details",
            "Properties",
            new { id });
    }

    // =====================================
    // Book Appointment + Notify Agent
    // =====================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Appointment(
        int id,
        DateTime startsAt)
    {
        if (startsAt <= DateTime.Now)
        {
            return BadRequest(
                "موعد المعاينة يجب أن يكون في المستقبل");
        }

        var property = await db.Properties
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (property == null)
            return NotFound();

        var userId = users.GetUserId(User)!;
        var startsAtUtc = startsAt.ToUniversalTime();

        // Save viewing appointment
        db.ViewingAppointments.Add(new ViewingAppointment
        {
            PropertyId = id,
            UserId = userId,
            AgentId = property.AgentId,
            StartsAt = startsAtUtc,
            EndsAt = startsAtUtc.AddHours(1),
            Status = AppointmentStatus.New,
            CreatedAt = DateTime.UtcNow
        });

        // Notify assigned agent
        if (!string.IsNullOrWhiteSpace(property.AgentId))
        {
            db.Notifications.Add(new Notification
            {
                UserId = property.AgentId,
                Text = $"تم حجز معاينة جديدة للعقار {property.Reference}",
                Read = false,
                CreatedAt = DateTime.UtcNow
            });
        }

        // Save appointment and notification together
        await db.SaveChangesAsync();

        TempData["Success"] = "تم استلام طلب المعاينة بنجاح";

        return RedirectToAction(
            "Details",
            "Properties",
            new { id });
    }

    // =====================================
    // My Appointments
    // =====================================

    [HttpGet]
    public async Task<IActionResult> MyAppointments()
    {
        var userId = users.GetUserId(User)!;

        var appointments = await db.ViewingAppointments
            .Include(a => a.Property)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return View(appointments);
    }
}