using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using InventoryManagementSystem.Models.ViewModels;
using System.Security.Claims;

namespace InventoryManagementSystem.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _context;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ModelState.AddModelError("", "Email and password are required.");
            return View();
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            ModelState.AddModelError("", "Invalid login attempt.");
            return View();
        }
        if (user.IsBlocked)
        {
            ModelState.AddModelError("", "Your account has been blocked. Contact an administrator.");
            return View();
        }

        var result = await _signInManager.PasswordSignInAsync(user, password, isPersistent: true, lockoutOnFailure: false);
        if (result.Succeeded)
            return LocalRedirect(returnUrl ?? "/");

        ModelState.AddModelError("", "Invalid login attempt.");
        return View();
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string email, string password, string? displayName)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ModelState.AddModelError("", "Email and password are required.");
            return View();
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName ?? email.Split('@')[0]
        };

        var result = await _userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(user, "User");
            await _signInManager.SignInAsync(user, isPersistent: true);
            return RedirectToAction("Index", "Home");
        }

        foreach (var error in result.Errors)
            ModelState.AddModelError("", error.Description);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ExternalLogin(string provider, string? returnUrl = null)
    {
        var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Account", new { returnUrl });
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return Challenge(properties, provider);
    }

    [HttpGet]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
    {
        if (remoteError != null)
        {
            TempData["Error"] = $"Error from external provider: {remoteError}";
            return RedirectToAction(nameof(Login));
        }

        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
            return RedirectToAction(nameof(Login));

        var signInResult = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: true);
        if (signInResult.Succeeded)
        {
            var existingUser = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
            if (existingUser?.IsBlocked == true)
            {
                await _signInManager.SignOutAsync();
                TempData["Error"] = "Your account has been blocked.";
                return RedirectToAction(nameof(Login));
            }
            return LocalRedirect(returnUrl ?? "/");
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        var name = info.Principal.FindFirstValue(ClaimTypes.Name);

        if (string.IsNullOrEmpty(email))
        {
            TempData["Error"] = "Email not provided by the external login provider.";
            return RedirectToAction(nameof(Login));
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = name ?? email.Split('@')[0],
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                TempData["Error"] = "Failed to create account.";
                return RedirectToAction(nameof(Login));
            }
            await _userManager.AddToRoleAsync(user, "User");
        }

        var addLoginResult = await _userManager.AddLoginAsync(user, info);
        if (addLoginResult.Succeeded)
        {
            await _signInManager.SignInAsync(user, isPersistent: true);
            return LocalRedirect(returnUrl ?? "/");
        }

        TempData["Error"] = "Failed to add external login.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    public async Task<IActionResult> Profile(string? id = null)
    {
        var userId = id ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return RedirectToAction("Login");

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();

        var ownedInventories = await _context.Inventories
            .Include(i => i.Creator).Include(i => i.Items)
            .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
            .Where(i => i.CreatorId == userId)
            .Select(i => new InventoryListViewModel
            {
                Id = i.Id, Title = i.Title, Description = i.Description,
                ImageUrl = i.ImageUrl, Category = i.Category,
                CreatorName = i.Creator.DisplayName ?? i.Creator.Email ?? "Unknown",
                CreatorId = i.CreatorId, CreatedAt = i.CreatedAt,
                ItemCount = i.Items.Count,
                Tags = i.InventoryTags.Select(it => it.Tag.Name).ToList()
            }).ToListAsync();

        var accessibleInventories = await _context.InventoryAccesses
            .Where(ia => ia.UserId == userId)
            .Include(ia => ia.Inventory).ThenInclude(i => i.Creator)
            .Include(ia => ia.Inventory).ThenInclude(i => i.Items)
            .Include(ia => ia.Inventory).ThenInclude(i => i.InventoryTags).ThenInclude(it => it.Tag)
            .Select(ia => new InventoryListViewModel
            {
                Id = ia.Inventory.Id, Title = ia.Inventory.Title,
                Description = ia.Inventory.Description,
                ImageUrl = ia.Inventory.ImageUrl, Category = ia.Inventory.Category,
                CreatorName = ia.Inventory.Creator.DisplayName ?? ia.Inventory.Creator.Email ?? "Unknown",
                CreatorId = ia.Inventory.CreatorId, CreatedAt = ia.Inventory.CreatedAt,
                ItemCount = ia.Inventory.Items.Count,
                Tags = ia.Inventory.InventoryTags.Select(it => it.Tag.Name).ToList()
            }).ToListAsync();

        var publicInventories = await _context.Inventories
            .Include(i => i.Creator).Include(i => i.Items)
            .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
            .Where(i => i.IsPublic && i.CreatorId != userId)
            .Select(i => new InventoryListViewModel
            {
                Id = i.Id, Title = i.Title, Description = i.Description,
                ImageUrl = i.ImageUrl, Category = i.Category,
                CreatorName = i.Creator.DisplayName ?? i.Creator.Email ?? "Unknown",
                CreatorId = i.CreatorId, CreatedAt = i.CreatedAt,
                ItemCount = i.Items.Count,
                Tags = i.InventoryTags.Select(it => it.Tag.Name).ToList()
            }).ToListAsync();

        var allAccessible = accessibleInventories.Union(publicInventories).DistinctBy(i => i.Id).ToList();

        return View(new UserProfileViewModel
        {
            UserId = userId, DisplayName = user.DisplayName,
            Email = user.Email, CreatedAt = user.CreatedAt,
            OwnedInventories = ownedInventories,
            AccessibleInventories = allAccessible
        });
    }

    [HttpPost]
    public IActionResult SetTheme(string theme)
    {
        Response.Cookies.Append("theme", theme, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true
        });
        return Ok();
    }

    [HttpPost]
    public IActionResult SetLanguage(string culture, string returnUrl)
    {
        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true });
        return LocalRedirect(returnUrl ?? "/");
    }

    public IActionResult AccessDenied() => View();
}
