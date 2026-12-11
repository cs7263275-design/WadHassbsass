using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Data;
using WadHasabo.RealEstate.Models;
using WadHasabo.RealEstate.Services;

namespace WadHasabo.RealEstate.Controllers;

[Authorize(Roles = "SuperAdmin,CompanyAdmin,Manager,Employee,Admin,Agent")]
public class DashboardController(AppDbContext db, ITenantService tenant) : Controller
{
    public async Task<IActionResult> Index()
    {
        var agent = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var isSuperAdmin = await tenant.IsSuperAdminAsync();
        var isCompanyAdmin = isSuperAdmin ||
                             User.IsInRole("CompanyAdmin") ||
                             User.IsInRole("Manager") ||
                             User.IsInRole("Admin");

        var properties = db.Properties.AsQueryable();
        var archivedProperties = db.Properties.IgnoreQueryFilters().Where(x => x.IsDeleted);
        var inquiries = db.Inquiries.AsQueryable();
        var appointments = db.ViewingAppointments.AsQueryable();
        var deals = db.Deals.AsQueryable();

        // عزل البيانات حسب الشركة
        if (!isSuperAdmin)
        {
            var companyId = await tenant.GetCurrentCompanyIdAsync();
            if (!companyId.HasValue)
                return Forbid();

            var cid = companyId.Value;
            properties = properties.Where(x => x.CompanyId == cid);
            archivedProperties = archivedProperties.Where(x => x.CompanyId == cid);
            inquiries = inquiries.Where(x => x.Property.CompanyId == cid);
            appointments = appointments.Where(x => x.Property.CompanyId == cid);
            deals = deals.Where(x => x.Property.CompanyId == cid);
        }

        // تصفية إضافية للوكيل أو الموظف ليرى عقاراته وصفقاته فقط
        if (!isCompanyAdmin)
        {
            properties = properties.Where(x => x.AgentId == agent);
            inquiries = inquiries.Where(x => x.Property.AgentId == agent);
            appointments = appointments.Where(x => x.Property.AgentId == agent);
            deals = deals.Where(x => x.AgentId == agent);
        }

        ViewBag.Total = await properties.CountAsync();
        ViewBag.Available = await properties.CountAsync(x => x.Status == PropertyState.Available);
        ViewBag.Sold = await properties.CountAsync(x => x.Status == PropertyState.Sold);
        ViewBag.Rented = await properties.CountAsync(x => x.Status == PropertyState.Rented);
        ViewBag.Archived = isCompanyAdmin ? await archivedProperties.CountAsync() : 0;

        ViewBag.Inquiries = await inquiries.CountAsync(x => !x.IsRead);
        ViewBag.Appointments = await appointments.CountAsync();
        ViewBag.Deals = await deals.CountAsync();
        ViewBag.Sales = await deals
            .Where(x => x.Status == DealStatus.Completed && x.Kind == ListingKind.Sale)
            .SumAsync(x => (decimal?)x.Amount) ?? 0;
        ViewBag.Commissions = await deals
            .Where(x => x.Status == DealStatus.Completed)
            .SumAsync(x => (decimal?)x.Commission) ?? 0;

        var types = await properties
            .GroupBy(x => x.Type)
            .Select(x => new { name = x.Key, count = x.Count() })
            .ToListAsync();

        ViewBag.Labels = JsonSerializer.Serialize(types.Select(x => x.name));
        ViewBag.Values = JsonSerializer.Serialize(types.Select(x => x.count));

        return View();
    }
}