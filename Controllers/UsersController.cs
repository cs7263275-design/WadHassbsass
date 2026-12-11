using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Models;
using WadHasabo.RealEstate.Services;

namespace WadHasabo.RealEstate.Controllers;

[Authorize(Roles = "SuperAdmin,CompanyAdmin,Admin")]
[Route("Management/Users")]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly ITenantService _tenant;

    private static readonly string[] AllowedEmployeeRoles = ["Manager", "Agent", "Employee"];

    public UsersController(
        UserManager<ApplicationUser> users,
        ITenantService tenant)
    {
        _users = users;
        _tenant = tenant;
    }

    // عرض المستخدمين والموظفين مع عزل الشركات
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var query = _users.Users.AsQueryable();

        if (!await _tenant.IsSuperAdminAsync())
        {
            var companyId = await _tenant.GetCurrentCompanyIdAsync();
            if (!companyId.HasValue)
                return Forbid();

            query = query.Where(x => x.CompanyId == companyId.Value);
        }

        var allUsers = await query
            .OrderBy(x => x.DisplayName)
            .ToListAsync();

        var result = new List<UserRoleViewModel>();

        foreach (var user in allUsers)
        {
            var roles = await _users.GetRolesAsync(user);
            var isLockedOut = await _users.IsLockedOutAsync(user);

            result.Add(new UserRoleViewModel
            {
                Id = user.Id,
                DisplayName = user.DisplayName,
                Email = user.Email ?? "",
                Roles = string.Join(", ", roles),
                IsLockedOut = isLockedOut
            });
        }

        return View(result);
    }

    // إضافة موظف جديد تابع للشركة الحالية
    [HttpPost("CreateEmployee")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEmployee(CreateEmployeeViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "يرجى التأكد من إدخال جميع بيانات الموظف بشكل صحيح (كلمة المرور 10 أحرف على الأقل مع رمز).";
            return RedirectToAction(nameof(Index));
        }

        if (!AllowedEmployeeRoles.Contains(model.Role))
        {
            TempData["Error"] = "الصلاحية المختارة غير مسموح بها.";
            return RedirectToAction(nameof(Index));
        }

        var companyId = await _tenant.GetCurrentCompanyIdAsync();
        if (!companyId.HasValue)
        {
            TempData["Error"] = "حسابك غير مرتبط بشركة لإضافة موظفين.";
            return RedirectToAction(nameof(Index));
        }

        var email = model.Email.Trim();
        if (await _users.FindByEmailAsync(email) != null)
        {
            TempData["Error"] = "هذا البريد الإلكتروني مستخدم بالفعل.";
            return RedirectToAction(nameof(Index));
        }

        var employee = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = model.DisplayName.Trim(),
            CompanyId = companyId.Value,
            JoinedAt = DateTime.UtcNow,
            LockoutEnabled = true
        };

        var createResult = await _users.CreateAsync(employee, model.Password);
        if (!createResult.Succeeded)
        {
            TempData["Error"] = string.Join(" | ", createResult.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Index));
        }

        await _users.AddToRoleAsync(employee, model.Role);

        TempData["Success"] = $"تم إضافة الموظف {employee.DisplayName} بنجاح.";
        return RedirectToAction(nameof(Index));
    }

    // تعطيل أو تفعيل حساب موظف
    [HttpPost("ToggleLock")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return BadRequest();

        var currentUserId = _users.GetUserId(User);
        var user = await _users.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        // التحقق من عزل الشركات
        if (!await _tenant.IsSuperAdminAsync())
        {
            var currentCompanyId = await _tenant.GetCurrentCompanyIdAsync();
            if (!currentCompanyId.HasValue || user.CompanyId != currentCompanyId.Value)
                return Forbid();
        }

        // حماية الحساب الحالي وحسابات المديرين
        if (user.Id == currentUserId ||
            await _users.IsInRoleAsync(user, "SuperAdmin") ||
            await _users.IsInRoleAsync(user, "CompanyAdmin") ||
            await _users.IsInRoleAsync(user, "Admin"))
        {
            return Forbid();
        }

        var isCurrentlyLocked = await _users.IsLockedOutAsync(user);

        if (isCurrentlyLocked)
        {
            await _users.SetLockoutEndDateAsync(user, null);
            TempData["Success"] = $"تم تفعيل حساب {user.DisplayName} بنجاح.";
        }
        else
        {
            await _users.SetLockoutEnabledAsync(user, true);
            await _users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            TempData["Success"] = $"تم تعطيل حساب {user.DisplayName} بنجاح.";
        }

        return RedirectToAction(nameof(Index));
    }

    // ترقية العميل إلى وكيل عقاري مع التحقق من الشركة
    [HttpPost("PromoteToAgent")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PromoteToAgent(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return BadRequest();

        var currentUserId = _users.GetUserId(User);
        var user = await _users.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        if (!await _tenant.IsSuperAdminAsync())
        {
            var currentCompanyId = await _tenant.GetCurrentCompanyIdAsync();
            if (!currentCompanyId.HasValue || user.CompanyId != currentCompanyId.Value)
                return Forbid();
        }

        if (user.Id == currentUserId)
            return Forbid();

        if (await _users.IsInRoleAsync(user, "SuperAdmin") ||
            await _users.IsInRoleAsync(user, "CompanyAdmin") ||
            await _users.IsInRoleAsync(user, "Admin"))
        {
            return Forbid();
        }

        if (await _users.IsInRoleAsync(user, "Agent"))
        {
            TempData["Error"] = "هذا المستخدم وكيل عقاري بالفعل.";
            return RedirectToAction(nameof(Index));
        }

        if (!await _users.IsInRoleAsync(user, "Customer"))
        {
            TempData["Error"] = "يمكن ترقية حسابات العملاء فقط.";
            return RedirectToAction(nameof(Index));
        }

        var addResult = await _users.AddToRoleAsync(user, "Agent");
        if (!addResult.Succeeded)
        {
            TempData["Error"] = "فشلت عملية تعيين الوكيل العقاري.";
            return RedirectToAction(nameof(Index));
        }

        var removeResult = await _users.RemoveFromRoleAsync(user, "Customer");
        if (!removeResult.Succeeded)
        {
            var rollback = await _users.RemoveFromRoleAsync(user, "Agent");
            TempData["Error"] = rollback.Succeeded
                ? "فشلت الترقية وتم التراجع عنها."
                : "تعذر إكمال الترقية والتراجع عنها. راجع صلاحيات الحساب.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "تم تعيين المستخدم وكيلاً عقارياً بنجاح.";
        return RedirectToAction(nameof(Index));
    }
}

public class UserRoleViewModel
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Roles { get; set; } = "";
    public bool IsLockedOut { get; set; }
}

public class CreateEmployeeViewModel
{
    [Required, MaxLength(120)]
    public string DisplayName { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, MinLength(10)]
    public string Password { get; set; } = "";

    [Required]
    public string Role { get; set; } = "Agent";
}