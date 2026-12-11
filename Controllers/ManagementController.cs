using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Data;
using WadHasabo.RealEstate.Models;
using WadHasabo.RealEstate.Services;

namespace WadHasabo.RealEstate.Controllers;

[Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
public class ManagementController(
    AppDbContext db,
    DealService deals,
    UserManager<ApplicationUser> users,
    IFileStorage storage,
    ITenantService tenant) : Controller
{
    private bool IsCompanyManager(bool isSuperAdmin)
    {
        return isSuperAdmin ||
               User.IsInRole("CompanyAdmin") ||
               User.IsInRole("Manager") ||
               User.IsInRole("Admin");
    }

    private async Task<bool> CanAccessPropertyAsync(Property property)
    {
        if (await tenant.IsSuperAdminAsync())
            return true;

        var companyId = await tenant.GetCurrentCompanyIdAsync();
        if (!companyId.HasValue || property.CompanyId != companyId.Value)
            return false;

        if (IsCompanyManager(false))
            return true;

        return property.AgentId == users.GetUserId(User);
    }

    private async Task<HashSet<string>> GetAllowedCustomerIdsForCompanyAsync(int companyId)
    {
        var inquiryCustomerIds = await db.Inquiries
            .AsNoTracking()
            .Where(i => i.Property.CompanyId == companyId && !string.IsNullOrEmpty(i.UserId))
            .Select(i => i.UserId)
            .Distinct()
            .ToListAsync();

        var appointmentCustomerIds = await db.ViewingAppointments
            .AsNoTracking()
            .Where(a => a.Property.CompanyId == companyId && !string.IsNullOrEmpty(a.UserId))
            .Select(a => a.UserId)
            .Distinct()
            .ToListAsync();

        var dealCustomerIds = await db.Deals
            .AsNoTracking()
            .Where(d => d.Property.CompanyId == companyId && !string.IsNullOrEmpty(d.CustomerId))
            .Select(d => d.CustomerId)
            .Distinct()
            .ToListAsync();

        var directCompanyCustomerIds = await db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId)
            .Select(u => u.Id)
            .ToListAsync();

        var allowedIds = new HashSet<string>(inquiryCustomerIds);
        allowedIds.UnionWith(appointmentCustomerIds);
        allowedIds.UnionWith(dealCustomerIds);
        allowedIds.UnionWith(directCompanyCustomerIds);

        return allowedIds;
    }

    // ==========================================
    // Dashboard
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var userId = users.GetUserId(User);
        var isSuperAdmin = await tenant.IsSuperAdminAsync();
        var isAdmin = IsCompanyManager(isSuperAdmin);
        int? companyId = null;

        if (!isSuperAdmin)
        {
            companyId = await tenant.GetCurrentCompanyIdAsync();
            if (!companyId.HasValue)
                return Forbid();
        }

        var properties = db.Properties.AsNoTracking();
        var appointments = db.ViewingAppointments.AsNoTracking();
        var inquiries = db.Inquiries.AsNoTracking();
        var dealsQuery = db.Deals.AsNoTracking();

        if (!isSuperAdmin && companyId.HasValue)
        {
            var cid = companyId.Value;
            properties = properties.Where(p => p.CompanyId == cid);
            appointments = appointments.Where(a => a.Property.CompanyId == cid);
            inquiries = inquiries.Where(i => i.Property.CompanyId == cid);
            dealsQuery = dealsQuery.Where(d => d.Property.CompanyId == cid);
        }

        if (!isAdmin)
        {
            properties = properties.Where(p => p.AgentId == userId);
            appointments = appointments.Where(a => a.AgentId == userId);
            inquiries = inquiries.Where(i => i.Property.AgentId == userId);
            dealsQuery = dealsQuery.Where(d => d.AgentId == userId);
        }

        ViewBag.TotalProperties =
            await properties.CountAsync();

        ViewBag.AvailableProperties =
            await properties.CountAsync(
                p => p.Status == PropertyState.Available);

        ViewBag.TotalAppointments =
            await appointments.CountAsync();

        ViewBag.ConfirmedAppointments =
            await appointments.CountAsync(
                a => a.Status == AppointmentStatus.Confirmed);

        ViewBag.TotalInquiries =
            await inquiries.CountAsync();

        ViewBag.UnreadInquiries =
            await inquiries.CountAsync(i => !i.IsRead);

        ViewBag.TotalDeals =
            await dealsQuery.CountAsync();

        ViewBag.TotalDealValue =
            await dealsQuery.SumAsync(d => (decimal?)d.Amount)
            ?? 0m;

        if (isSuperAdmin)
        {
            ViewBag.TotalUsers = await users.Users.CountAsync();
        }
        else if (isAdmin && companyId.HasValue)
        {
            var cid = companyId.Value;
            ViewBag.TotalUsers = await users.Users.CountAsync(u => u.CompanyId == cid);
        }
        else
        {
            ViewBag.TotalUsers = 0;
        }

        ViewBag.IsAdmin = isAdmin;

        // ==========================================
        // Property Charts
        // ==========================================

        ViewBag.ChartPropertyAvailable =
            await properties.CountAsync(
                p => p.Status == PropertyState.Available);

        ViewBag.ChartPropertyReserved =
            await properties.CountAsync(
                p => p.Status == PropertyState.Reserved);

        ViewBag.ChartPropertySold =
            await properties.CountAsync(
                p => p.Status == PropertyState.Sold);

        ViewBag.ChartPropertyRented =
            await properties.CountAsync(
                p => p.Status == PropertyState.Rented);

        ViewBag.ChartPropertyUnavailable =
            await properties.CountAsync(
                p => p.Status == PropertyState.Unavailable);

        ViewBag.ChartSale =
            await properties.CountAsync(
                p => p.ListingKind == ListingKind.Sale);

        ViewBag.ChartRent =
            await properties.CountAsync(
                p => p.ListingKind == ListingKind.Rent);

        // ==========================================
        // Monthly Charts
        // ==========================================

        var today = DateTime.UtcNow;

        var monthStarts = Enumerable.Range(0, 6)
            .Select(i => new DateTime(
                today.Year,
                today.Month,
                1).AddMonths(i - 5))
            .ToArray();

        var firstMonth = monthStarts[0];
        var endMonth = monthStarts[5].AddMonths(1);

        var dealDates = await dealsQuery
            .Where(d => d.CreatedAt >= firstMonth &&
                        d.CreatedAt < endMonth)
            .Select(d => d.CreatedAt)
            .ToListAsync();

        var inquiryDates = await inquiries
            .Where(i => i.CreatedAt >= firstMonth &&
                        i.CreatedAt < endMonth)
            .Select(i => i.CreatedAt)
            .ToListAsync();

        var appointmentDates = await appointments
            .Where(a => a.CreatedAt >= firstMonth &&
                        a.CreatedAt < endMonth)
            .Select(a => a.CreatedAt)
            .ToListAsync();

        ViewBag.ChartMonths = monthStarts
            .Select(m => m.ToString("yyyy-MM"))
            .ToArray();

        ViewBag.ChartDeals = monthStarts
            .Select(m => dealDates.Count(d =>
                d.Year == m.Year &&
                d.Month == m.Month))
            .ToArray();

        ViewBag.ChartInquiries = monthStarts
            .Select(m => inquiryDates.Count(d =>
                d.Year == m.Year &&
                d.Month == m.Month))
            .ToArray();

        ViewBag.ChartAppointments = monthStarts
            .Select(m => appointmentDates.Count(d =>
                d.Year == m.Year &&
                d.Month == m.Month))
            .ToArray();

        // ==========================================
        // Recent Activities
        // ==========================================

        var recentActivitiesQuery = db.AuditLogs.AsNoTracking();

        if (!isSuperAdmin)
        {
            if (isAdmin && companyId.HasValue)
            {
                var cid = companyId.Value;
                var companyUserIds = db.Users
                    .Where(u => u.CompanyId == cid)
                    .Select(u => u.Id);

                recentActivitiesQuery = recentActivitiesQuery
                    .Where(a => a.UserId != null && companyUserIds.Contains(a.UserId));
            }
            else
            {
                recentActivitiesQuery = recentActivitiesQuery
                    .Where(a => a.UserId == userId);
            }
        }

        ViewBag.RecentActivities = await recentActivitiesQuery
            .OrderByDescending(a => a.At)
            .ThenByDescending(a => a.Id)
            .Take(10)
            .ToListAsync();

        // ==========================================
        // Notifications
        // ==========================================

        var notificationsQuery = db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        ViewBag.UnreadNotifications =
            await notificationsQuery.CountAsync(n => !n.Read);

        ViewBag.RecentNotifications =
            await notificationsQuery
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .Take(5)
                .ToListAsync();

        return View();
    }

    // ==========================================
    // Mark Notification as Read
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(int id)
    {
        var userId = users.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var notification = await db.Notifications
            .FirstOrDefaultAsync(n =>
                n.Id == id &&
                n.UserId == userId);

        if (notification == null)
            return NotFound();

        if (!notification.Read)
        {
            notification.Read = true;
            await db.SaveChangesAsync();
        }

        TempData["Success"] =
            "تم تحديد الإشعار كمقروء";

        return RedirectToAction(nameof(Dashboard));
    }

    // ==========================================
    // Appointments
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Appointments()
    {
        var userId = users.GetUserId(User);
        var isSuperAdmin = await tenant.IsSuperAdminAsync();
        var isAdmin = IsCompanyManager(isSuperAdmin);

        var query = db.ViewingAppointments
            .Include(a => a.Property)
            .AsQueryable();

        if (!isSuperAdmin)
        {
            var companyId = await tenant.GetCurrentCompanyIdAsync();
            if (!companyId.HasValue)
                return Forbid();

            var cid = companyId.Value;
            query = query.Where(a => a.Property.CompanyId == cid);
        }

        if (!isAdmin)
        {
            query = query.Where(a => a.AgentId == userId);
        }

        var result = await query
            .OrderByDescending(a => a.StartsAt)
            .ToListAsync();

        return View(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAppointment(
        int id,
        AppointmentStatus status)
    {
        var appointment = await db.ViewingAppointments
            .Include(a => a.Property)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
            return NotFound();

        if (!await CanAccessPropertyAsync(appointment.Property))
        {
            return Forbid();
        }

        if (status == AppointmentStatus.Confirmed)
        {
            var hasConflict = await db.ViewingAppointments
                .AnyAsync(a =>
                    a.Id != id &&
                    a.AgentId == appointment.AgentId &&
                    a.Status == AppointmentStatus.Confirmed &&
                    a.StartsAt < appointment.EndsAt &&
                    appointment.StartsAt < a.EndsAt);

            if (hasConflict)
            {
                TempData["Error"] =
                    "الموعد يتعارض مع معاينة مؤكدة";

                return RedirectToAction(nameof(Appointments));
            }
        }

        appointment.Status = status;
        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Appointments));
    }

    // ==========================================
    // Inquiries
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Inquiries()
    {
        var userId = users.GetUserId(User);
        var isSuperAdmin = await tenant.IsSuperAdminAsync();
        var isAdmin = IsCompanyManager(isSuperAdmin);

        var query = db.Inquiries
            .Include(i => i.Property)
            .AsQueryable();

        if (!isSuperAdmin)
        {
            var companyId = await tenant.GetCurrentCompanyIdAsync();
            if (!companyId.HasValue)
                return Forbid();

            var cid = companyId.Value;
            query = query.Where(i => i.Property.CompanyId == cid);
        }

        if (!isAdmin)
        {
            query = query.Where(i => i.Property.AgentId == userId);
        }

        var result = await query
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        return View(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReadInquiry(int id)
    {
        var inquiry = await db.Inquiries
            .Include(i => i.Property)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (inquiry == null)
            return NotFound();

        if (!await CanAccessPropertyAsync(inquiry.Property))
        {
            return Forbid();
        }

        inquiry.IsRead = true;
        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Inquiries));
    }

    // ==========================================
    // Deals - Dropdown Lists
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Deals()
    {
        var userId = users.GetUserId(User);
        var isSuperAdmin = await tenant.IsSuperAdminAsync();
        var isAdmin = IsCompanyManager(isSuperAdmin);
        int? companyId = null;

        var propertiesQuery = db.Properties
            .AsNoTracking()
            .Where(p => p.Status == PropertyState.Available && !p.IsDeleted);

        var dealsQuery = db.Deals
            .Include(d => d.Property)
            .AsQueryable();

        if (!isSuperAdmin)
        {
            companyId = await tenant.GetCurrentCompanyIdAsync();
            if (!companyId.HasValue)
                return Forbid();

            var cid = companyId.Value;
            propertiesQuery = propertiesQuery.Where(p => p.CompanyId == cid);
            dealsQuery = dealsQuery.Where(d => d.Property.CompanyId == cid);
        }

        if (!isAdmin)
        {
            propertiesQuery = propertiesQuery.Where(p => p.AgentId == userId);
            dealsQuery = dealsQuery.Where(d => d.AgentId == userId);
        }

        var availableProperties = await propertiesQuery
            .OrderBy(p => p.Title)
            .Select(p => new
            {
                p.Id,
                p.Title
            })
            .ToListAsync();

        ViewBag.AvailableProperties = availableProperties
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"WH-{p.Id:000000} - {p.Title}"
            })
            .ToList();

        var allCustomers = await users.GetUsersInRoleAsync("Customer");
        IEnumerable<ApplicationUser> filteredCustomers = allCustomers;

        if (!isSuperAdmin && companyId.HasValue)
        {
            var allowedCustomerIds = await GetAllowedCustomerIdsForCompanyAsync(companyId.Value);
            filteredCustomers = allCustomers.Where(u => allowedCustomerIds.Contains(u.Id));
        }

        ViewBag.Customers = filteredCustomers
            .OrderBy(u => u.DisplayName ?? u.UserName)
            .Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = string.IsNullOrWhiteSpace(u.DisplayName)
                    ? (u.Email ?? u.UserName ?? u.Id)
                    : $"{u.DisplayName} - {u.Email ?? u.UserName}"
            })
            .ToList();

        var result = await dealsQuery
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        return View(result);
    }

    // ==========================================
    // Create Deal
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDeal(
        int propertyId,
        string customerId,
        decimal amount,
        decimal commission)
    {
        var property = await db.Properties
            .FirstOrDefaultAsync(p =>
                p.Id == propertyId &&
                !p.IsDeleted);

        if (property == null)
            return NotFound();

        if (!await CanAccessPropertyAsync(property))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(customerId))
            return BadRequest("يجب اختيار العميل.");

        var customer = await users.FindByIdAsync(customerId);

        if (customer == null ||
            !await users.IsInRoleAsync(customer, "Customer"))
        {
            return BadRequest("العميل المحدد غير صالح.");
        }

        if (!await tenant.IsSuperAdminAsync())
        {
            var currentCompanyId = await tenant.GetCurrentCompanyIdAsync();
            if (!currentCompanyId.HasValue)
                return Forbid();

            var allowedCustomerIds = await GetAllowedCustomerIdsForCompanyAsync(currentCompanyId.Value);
            if (!allowedCustomerIds.Contains(customerId))
            {
                return BadRequest("لا يمكن إنشاء صفقة مع عميل غير مرتبط بعقارات أو تعاملات هذه الشركة.");
            }
        }

        if (property.Status != PropertyState.Available ||
            amount <= 0 ||
            commission < 0 ||
            commission > amount)
        {
            return BadRequest("بيانات الصفقة غير صالحة.");
        }

        db.Deals.Add(new Deal
        {
            PropertyId = propertyId,
            CustomerId = customerId,
            AgentId = property.AgentId,
            Amount = amount,
            Commission = commission,
            Kind = property.ListingKind
        });

        await db.SaveChangesAsync();

        TempData["Success"] =
            "تم إنشاء الصفقة بنجاح";

        return RedirectToAction(nameof(Deals));
    }

    // ==========================================
    // Complete Deal
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteDeal(int id)
    {
        var deal = await db.Deals
            .Include(d => d.Property)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (deal == null)
            return NotFound();

        if (!await CanAccessPropertyAsync(deal.Property))
        {
            return Forbid();
        }

        try
        {
            await deals.Complete(
                id,
                users.GetUserId(User));
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Deals));
    }

    // ==========================================
    // Documents
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadDocument(
        int propertyId,
        IFormFile file)
    {
        var property = await db.Properties.FindAsync(propertyId);

        if (property == null)
            return NotFound();

        if (!await CanAccessPropertyAsync(property))
        {
            return Forbid();
        }

        var saved = await storage.SaveDocument(file);

        db.PropertyDocuments.Add(new PropertyDocument
        {
            PropertyId = propertyId,
            FilePath = saved.Path,
            ContentType = saved.ContentType,
            OriginalName = Path.GetFileName(file.FileName)
        });

        await db.SaveChangesAsync();

        return RedirectToAction(
            "Details",
            "Properties",
            new { id = propertyId });
    }

    [HttpGet]
    public async Task<IActionResult> Documents(int propertyId)
    {
        var property = await db.Properties.FindAsync(propertyId);

        if (property == null)
            return NotFound();

        if (!await CanAccessPropertyAsync(property))
        {
            return Forbid();
        }

        var documents = await db.PropertyDocuments
            .Where(d => d.PropertyId == propertyId)
            .ToListAsync();

        return View(documents);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadDocument(int id)
    {
        var document = await db.PropertyDocuments
            .Include(d => d.Property)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (document == null)
            return NotFound();

        if (!await CanAccessPropertyAsync(document.Property))
        {
            return Forbid();
        }

        return File(
            await storage.OpenDocument(document.FilePath),
            document.ContentType,
            document.OriginalName);
    }
}