using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Models;
using InventoryManagementSystem.Models.ViewModels;

namespace InventoryManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(UserManager<ApplicationUser> userManager)
    { _userManager = userManager; }

    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users.ToListAsync();
        var model = new AdminUserListViewModel();
        foreach (var user in users)
        {
            model.Users.Add(new AdminUserViewModel
            {
                Id = user.Id, DisplayName = user.DisplayName, Email = user.Email,
                IsBlocked = user.IsBlocked, IsAdmin = await _userManager.IsInRoleAsync(user, "Admin"),
                CreatedAt = user.CreatedAt
            });
        }
        return View(model);
    }

    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Block(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user != null) { user.IsBlocked = true; await _userManager.UpdateAsync(user); }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user != null) { user.IsBlocked = false; await _userManager.UpdateAsync(user); }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user != null) await _userManager.DeleteAsync(user);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> MakeAdmin(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user != null && !await _userManager.IsInRoleAsync(user, "Admin"))
            await _userManager.AddToRoleAsync(user, "Admin");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAdmin(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
            await _userManager.RemoveFromRoleAsync(user, "Admin");
        return RedirectToAction(nameof(Index));
    }
}
