using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Data;
using WadHasabo.RealEstate.Models;
using WadHasabo.RealEstate.Services;

namespace WadHasabo.RealEstate.Controllers;

public class CompaniesController(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signInManager,
    IFileStorage storage,
    ITenantService tenant) : Controller
{
    // ==========================================
    // لوحة المدير العام: عرض جميع الشركات
    // ==========================================
    [Authorize(Roles = "SuperAdmin")]
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var companies = await db.Companies
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CompanySummaryViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Email = c.Email,
                PhoneNumber = c.PhoneNumber,
                LogoUrl = c.LogoUrl,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                UsersCount = c.Users.Count,
                PropertiesCount = c.Properties.Count
            })
            .ToListAsync();

        return View(companies);
    }

    // ==========================================
    // تسجيل شركة عقارية جديدة
    // ==========================================
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterCompanyViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterCompanyViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var normalizedSlug = model.Slug.Trim().ToLowerInvariant().Replace(" ", "-");

        if (await db.Companies.AnyAsync(c => c.Slug == normalizedSlug))
        {
            ModelState.AddModelError(nameof(model.Slug), "هذا المعرّف (Slug) مستخدم بالفعل لشركة أخرى.");
            return View(model);
        }

        if (await users.FindByEmailAsync(model.AdminEmail) != null)
        {
            ModelState.AddModelError(nameof(model.AdminEmail), "البريد الإلكتروني للمدير مستخدم بالفعل.");
            return View(model);
        }

        string? logoUrl = null;
        if (model.Logo != null && model.Logo.Length > 0)
        {
            try
            {
                logoUrl = await storage.SaveImage(model.Logo);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(nameof(model.Logo), $"تعذر رفع الشعار: {ex.Message}");
                return View(model);
            }
        }

        var company = new Company
        {
            Name = model.CompanyName.Trim(),
            Slug = normalizedSlug,
            Email = model.CompanyEmail?.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim(),
            Address = model.Address?.Trim(),
            LogoUrl = logoUrl,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        db.Companies.Add(company);
        await db.SaveChangesAsync();

        var adminUser = new ApplicationUser
        {
            UserName = model.AdminEmail.Trim(),
            Email = model.AdminEmail.Trim(),
            EmailConfirmed = true,
            DisplayName = model.AdminDisplayName.Trim(),
            CompanyId = company.Id,
            JoinedAt = DateTime.UtcNow
        };

        var createResult = await users.CreateAsync(adminUser, model.Password);
        if (!createResult.Succeeded)
        {
            // التراجع عن إنشاء الشركة في حال فشل إنشاء حساب المدير
            db.Companies.Remove(company);
            await db.SaveChangesAsync();

            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await users.AddToRoleAsync(adminUser, "CompanyAdmin");
        await signInManager.SignInAsync(adminUser, isPersistent: false);

        TempData["Success"] = $"تم تسجيل شركة {company.Name} بنجاح! مرحباً بك في لوحة التحكم.";
        return RedirectToAction("Dashboard", "Management");
    }

    // ==========================================
    // إعدادات الشركة لمدير الشركة (CompanyAdmin)
    // ==========================================
    [Authorize(Roles = "CompanyAdmin")]
    [HttpGet]
    public async Task<IActionResult> CompanySettings()
    {
        var companyId = await tenant.GetCurrentCompanyIdAsync();
        if (!companyId.HasValue)
            return Forbid();

        var company = await db.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == companyId.Value);

        if (company == null)
            return NotFound();

        var vm = new CompanySettingsViewModel
        {
            Name = company.Name,
            Slug = company.Slug,
            Email = company.Email,
            PhoneNumber = company.PhoneNumber,
            Address = company.Address,
            CurrentLogoUrl = company.LogoUrl,
            IsActive = company.IsActive
        };

        return View(vm);
    }

    [Authorize(Roles = "CompanyAdmin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompanySettings(CompanySettingsViewModel model)
    {
        var companyId = await tenant.GetCurrentCompanyIdAsync();
        if (!companyId.HasValue)
            return Forbid();

        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId.Value);
        if (company == null)
            return NotFound();

        model.Slug = company.Slug;
        model.CurrentLogoUrl = company.LogoUrl;
        model.IsActive = company.IsActive;

        if (!ModelState.IsValid)
            return View(model);

        if (model.Logo != null && model.Logo.Length > 0)
        {
            try
            {
                company.LogoUrl = await storage.SaveImage(model.Logo);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(nameof(model.Logo), $"تعذر رفع الشعار: {ex.Message}");
                return View(model);
            }
        }

        company.Name = model.Name.Trim();
        company.Email = model.Email?.Trim();
        company.PhoneNumber = model.PhoneNumber?.Trim();
        company.Address = model.Address?.Trim();

        await db.SaveChangesAsync();

        TempData["Success"] = "تم حفظ إعدادات الشركة بنجاح.";
        return RedirectToAction(nameof(CompanySettings));
    }

    // ==========================================
    // تعديل بيانات شركة (SuperAdmin)
    // ==========================================
    [Authorize(Roles = "SuperAdmin")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var company = await db.Companies.FindAsync(id);
        if (company == null)
            return NotFound();

        return View(company);
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,Slug,Email,PhoneNumber,Address,IsActive")] Company input,
        IFormFile? logo)
    {
        var company = await db.Companies.FindAsync(id);
        if (company == null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(input);

        var normalizedSlug = input.Slug.Trim().ToLowerInvariant().Replace(" ", "-");
        if (await db.Companies.AnyAsync(c => c.Slug == normalizedSlug && c.Id != id))
        {
            ModelState.AddModelError(nameof(input.Slug), "هذا المعرّف (Slug) مستخدم لشركة أخرى.");
            return View(input);
        }

        company.Name = input.Name.Trim();
        company.Slug = normalizedSlug;
        company.Email = input.Email?.Trim();
        company.PhoneNumber = input.PhoneNumber?.Trim();
        company.Address = input.Address?.Trim();
        company.IsActive = input.IsActive;

        if (logo != null && logo.Length > 0)
        {
            company.LogoUrl = await storage.SaveImage(logo);
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "تم تحديث بيانات الشركة بنجاح.";
        return RedirectToAction(nameof(Index));
    }

    // ==========================================
    // تفعيل وتعطيل الشركة (SuperAdmin)
    // ==========================================
    [Authorize(Roles = "SuperAdmin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var company = await db.Companies.FindAsync(id);
        if (company == null)
            return NotFound();

        company.IsActive = !company.IsActive;
        await db.SaveChangesAsync();

        TempData["Success"] = company.IsActive
            ? $"تم تفعيل شركة {company.Name}."
            : $"تم تعطيل شركة {company.Name}.";

        return RedirectToAction(nameof(Index));
    }
}

public class CompanySettingsViewModel
{
    [Required(ErrorMessage = "اسم الشركة مطلوب")]
    [MaxLength(160)]
    public string Name { get; set; } = "";

    public string Slug { get; set; } = "";

    [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صالح")]
    [MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    public string? CurrentLogoUrl { get; set; }

    public bool IsActive { get; set; }

    public IFormFile? Logo { get; set; }
}

public class CompanySummaryViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? LogoUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int UsersCount { get; set; }
    public int PropertiesCount { get; set; }
}

public class RegisterCompanyViewModel
{
    [Required(ErrorMessage = "اسم الشركة مطلوب")]
    [MaxLength(160)]
    public string CompanyName { get; set; } = "";

    [Required(ErrorMessage = "معرّف الشركة (Slug) مطلوب بالإنجليزية")]
    [MaxLength(80)]
    public string Slug { get; set; } = "";

    [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صالح")]
    [MaxLength(256)]
    public string? CompanyEmail { get; set; }

    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    public IFormFile? Logo { get; set; }

    [Required(ErrorMessage = "اسم المدير المسؤول مطلوب")]
    [MaxLength(120)]
    public string AdminDisplayName { get; set; } = "";

    [Required(ErrorMessage = "البريد الإلكتروني للمدير مطلوب")]
    [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صالح")]
    public string AdminEmail { get; set; } = "";

    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [MinLength(10, ErrorMessage = "كلمة المرور يجب أن لا تقل عن 10 أحرف وتحتوي على رمز")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
    [Compare(nameof(Password), ErrorMessage = "كلمة المرور وتأكيدها غير متطابقتين")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}