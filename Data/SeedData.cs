using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WadHasabo.RealEstate.Models;

namespace WadHasabo.RealEstate.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // التحقق من إمكانية الاتصال بقاعدة البيانات أولاً
        if (!(await db.Database.CanConnectAsync()))
        {
            return;
        }

        // 1. إنشاء الأدوار (Roles) الأساسية وأدوار نظام الشركات (SaaS)
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var roleNames = new[]
        {
            "SuperAdmin",
            "CompanyAdmin",
            "Manager",
            "Employee",
            "Admin",
            "Agent",
            "Customer"
        };

        foreach (var name in roleNames)
        {
            if (!await roles.RoleExistsAsync(name))
            {
                await roles.CreateAsync(new IdentityRole(name));
            }
        }

        // 2. قراءة بيانات حساب المدير العام من متغيرات البيئة ثم الإعدادات
        var email = Environment.GetEnvironmentVariable("WADHASABO_ADMIN_EMAIL")
            ?? config["WADHASABO_ADMIN_EMAIL"];
        var password = Environment.GetEnvironmentVariable("WADHASABO_ADMIN_PASSWORD")
            ?? config["WADHASABO_ADMIN_PASSWORD"];

        // 3. إنشاء أو تأكيد دور حساب المدير العام (SuperAdmin فقط)
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
        {
            var normalizedEmail = email.Trim();
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await manager.FindByEmailAsync(normalizedEmail);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = normalizedEmail,
                    Email = normalizedEmail,
                    EmailConfirmed = true,
                    DisplayName = "مدير المنصة"
                };

                var result = await manager.CreateAsync(user, password);

                if (result.Succeeded)
                {
                    await manager.AddToRoleAsync(user, "SuperAdmin");
                }
            }
            else
            {
                if (!await manager.IsInRoleAsync(user, "SuperAdmin"))
                {
                    await manager.AddToRoleAsync(user, "SuperAdmin");
                }
            }
        }
    }
}