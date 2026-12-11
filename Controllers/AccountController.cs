using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Data;
using WadHasabo.RealEstate.Models;

namespace WadHasabo.RealEstate.Controllers;

public class AccountController(
    UserManager<ApplicationUser> manager,
    SignInManager<ApplicationUser> signin,
    AppDbContext db) : Controller
{
    // =========================
    // Register - GET
    // =========================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View();
    }

    // =========================
    // Register - POST
    // =========================

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        if (!ModelState.IsValid)
            return View(input);

        var user = new ApplicationUser
        {
            UserName = input.Email,
            Email = input.Email,
            DisplayName = input.Name
        };

        var result = await manager.CreateAsync(user, input.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(input);
        }

        var roleResult = await manager.AddToRoleAsync(user, "Customer");

        if (!roleResult.Succeeded)
        {
            // Prevent leaving a new account without its required role.
            var deleteResult = await manager.DeleteAsync(user);

            if (!deleteResult.Succeeded)
            {
                ModelState.AddModelError(
                    "",
                    "تعذر إكمال التسجيل. يرجى التواصل مع الإدارة.");
            }
            else
            {
                ModelState.AddModelError(
                    "",
                    "تعذر إكمال إنشاء الحساب. حاول مرة أخرى.");
            }

            return View(input);
        }

        await signin.SignInAsync(
            user,
            isPersistent: false);

        return RedirectToAction("Index", "Home");
    }

    // =========================
    // Login - GET
    // =========================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(
                Url.IsLocalUrl(returnUrl) ? returnUrl : "/");

        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    // =========================
    // Login - POST
    // =========================

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginInput input,
        string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;

        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        if (!ModelState.IsValid)
            return View(input);

        // التحقق من أن الشركة المرتبطة بالمستخدم نشطة ومفعّلة
        var user = await manager.FindByEmailAsync(input.Email);
        if (user != null &&
            user.CompanyId.HasValue &&
            !await manager.IsInRoleAsync(user, "SuperAdmin"))
        {
            var isCompanyActive = await db.Companies
                .AsNoTracking()
                .AnyAsync(c => c.Id == user.CompanyId.Value && c.IsActive);

            if (!isCompanyActive)
            {
                ModelState.AddModelError(
                    "",
                    "تم تعطيل حساب هذه الشركة حالياً. يرجى التواصل مع إدارة المنصة.");

                return View(input);
            }
        }

        var result = await signin.PasswordSignInAsync(
            input.Email,
            input.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return LocalRedirect(
                Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                "",
                "هذا الحساب معطّل من الإدارة أو موقوف مؤقتاً بسبب تكرار المحاولات الفاشلة.");

            return View(input);
        }

        if (result.RequiresTwoFactor)
        {
            ModelState.AddModelError(
                "",
                "هذا الحساب يتطلب تحققاً إضافياً، وهذه الخطوة غير مفعّلة حالياً. يرجى التواصل مع الإدارة.");

            return View(input);
        }

        if (result.IsNotAllowed)
        {
            ModelState.AddModelError(
                "",
                "لا يمكن تسجيل الدخول إلى هذا الحساب حالياً. يرجى التواصل مع الإدارة.");

            return View(input);
        }

        ModelState.AddModelError(
            "",
            "البريد الإلكتروني أو كلمة المرور غير صحيحة.");

        return View(input);
    }

    // =========================
    // Change Password - GET
    // =========================

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordInput());
    }

    // =========================
    // Change Password - POST
    // =========================

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var user = await manager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var result = await manager.ChangePasswordAsync(
            user,
            input.CurrentPassword,
            input.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var message = error.Code == "PasswordMismatch"
                    ? "كلمة المرور الحالية غير صحيحة."
                    : error.Description;

                ModelState.AddModelError("", message);
            }

            return View(input);
        }

        await signin.RefreshSignInAsync(user);

        TempData["Success"] = "تم تغيير كلمة المرور بنجاح.";
        return RedirectToAction(nameof(ChangePassword));
    }

    // =========================
    // Logout - POST
    // =========================

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signin.SignOutAsync();

        return RedirectToAction("Index", "Home");
    }

    // =========================
    // Access Denied
    // =========================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Denied()
    {
        return View();
    }
}

// =========================
// Register Input
// =========================

public class RegisterInput
{
    [Required(ErrorMessage = "الاسم مطلوب")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
    [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صحيح")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [MinLength(10, ErrorMessage = "كلمة المرور يجب ألا تقل عن 10 أحرف")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

// =========================
// Login Input
// =========================

public class LoginInput
{
    [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
    [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صحيح")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

// =========================
// Change Password Input
// =========================

public class ChangePasswordInput
{
    [Required(ErrorMessage = "كلمة المرور الحالية مطلوبة")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة")]
    [MinLength(10, ErrorMessage = "كلمة المرور الجديدة يجب ألا تقل عن 10 أحرف")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "تأكيد كلمة المرور الجديدة مطلوب")]
    [Compare(nameof(NewPassword), ErrorMessage = "تأكيد كلمة المرور غير متطابق مع كلمة المرور الجديدة")]
    [DataType(DataType.Password)]
    public string ConfirmNewPassword { get; set; } = "";
}