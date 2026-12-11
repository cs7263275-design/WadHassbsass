using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using WadHasabo.RealEstate.Models;

namespace WadHasabo.RealEstate.Services;

public interface ITenantService
{
    string? GetCurrentUserId();
    Task<int?> GetCurrentCompanyIdAsync();
    Task<bool> IsSuperAdminAsync();
}

public class TenantService : ITenantService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly UserManager<ApplicationUser> _userManager;

    public TenantService(
        IHttpContextAccessor httpContextAccessor,
        UserManager<ApplicationUser> userManager)
    {
        _httpContextAccessor = httpContextAccessor;
        _userManager = userManager;
    }

    public string? GetCurrentUserId()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    public async Task<int?> GetCurrentCompanyIdAsync()
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
            return null;

        var user = await _userManager.FindByIdAsync(userId);
        return user?.CompanyId;
    }

    public async Task<bool> IsSuperAdminAsync()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user == null || user.Identity?.IsAuthenticated != true)
            return false;

        if (user.IsInRole("SuperAdmin"))
            return true;

        var appUser = await _userManager.GetUserAsync(user);
        return appUser != null && await _userManager.IsInRoleAsync(appUser, "SuperAdmin");
    }
}