using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using InventoryManagementSystem.Models.ViewModels;
using InventoryManagementSystem.Services;
using System.Security.Claims;

namespace InventoryManagementSystem.Controllers;

public class ItemController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly CustomIdGenerator _idGenerator;

    public ItemController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, CustomIdGenerator idGenerator)
    { _context = context; _userManager = userManager; _idGenerator = idGenerator; }

    private async Task<bool> IsAdmin()
    {
        if (!User.Identity?.IsAuthenticated ?? true) return false;
        var user = await _userManager.GetUserAsync(User);
        return user != null && await _userManager.IsInRoleAsync(user, "Admin");
    }

    private async Task<bool> HasWriteAccess(Inventory inventory)
    {
        if (!User.Identity?.IsAuthenticated ?? true) return false;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return false;
        if (inventory.CreatorId == userId) return true;
        if (await IsAdmin()) return true;
        if (inventory.IsPublic) return true;
        return await _context.InventoryAccesses.AnyAsync(ia => ia.InventoryId == inventory.Id && ia.UserId == userId);
    }

    [Authorize][HttpGet]
    public async Task<IActionResult> Create(int inventoryId)
    {
        var inventory = await _context.Inventories.Include(i => i.CustomFields.OrderBy(cf => cf.DisplayOrder)).FirstOrDefaultAsync(i => i.Id == inventoryId);
        if (inventory == null) return NotFound();
        if (!await HasWriteAccess(inventory)) return Forbid();

        var customId = await _idGenerator.GenerateIdAsync(inventoryId);
        var model = new ItemCreateViewModel
        {
            InventoryId = inventoryId, CustomId = customId,
            FieldValues = inventory.CustomFields.Select(cf => new FieldValueViewModel { CustomFieldId = cf.Id }).ToList()
        };
        ViewData["CustomFields"] = inventory.CustomFields.ToList();
        return View(model);
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ItemCreateViewModel model)
    {
        var inventory = await _context.Inventories.Include(i => i.CustomFields).FirstOrDefaultAsync(i => i.Id == model.InventoryId);
        if (inventory == null) return NotFound();
        if (!await HasWriteAccess(inventory)) return Forbid();

        if (string.IsNullOrEmpty(model.CustomId))
            model.CustomId = await _idGenerator.GenerateIdAsync(model.InventoryId);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var item = new InventoryItem { CustomId = model.CustomId, InventoryId = model.InventoryId, CreatedById = userId };

        _context.InventoryItems.Add(item);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("CustomId", "This Custom ID already exists. Please use a different one.");
            ViewData["CustomFields"] = inventory.CustomFields.ToList();
            return View(model);
        }

        if (model.FieldValues != null)
        {
            foreach (var fv in model.FieldValues)
            {
                _context.ItemFieldValues.Add(new ItemFieldValue
                {
                    ItemId = item.Id, CustomFieldId = fv.CustomFieldId,
                    StringValue = fv.StringValue, NumericValue = fv.NumericValue, BooleanValue = fv.BooleanValue
                });
            }
            await _context.SaveChangesAsync();
        }
        return RedirectToAction("Details", "Inventory", new { id = model.InventoryId });
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await _context.InventoryItems
            .Include(i => i.Inventory).Include(i => i.CreatedBy).Include(i => i.Likes)
            .Include(i => i.FieldValues).ThenInclude(fv => fv.CustomField)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (item == null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var canEdit = false;
        if (userId != null)
        {
            var inventory = item.Inventory;
            canEdit = inventory.CreatorId == userId || await IsAdmin() || inventory.IsPublic
                || await _context.InventoryAccesses.AnyAsync(ia => ia.InventoryId == inventory.Id && ia.UserId == userId);
        }

        return View(new ItemDetailsViewModel
        {
            Id = item.Id, CustomId = item.CustomId, InventoryId = item.InventoryId,
            InventoryTitle = item.Inventory.Title,
            CreatedById = item.CreatedById, CreatedByName = item.CreatedBy.DisplayName ?? item.CreatedBy.Email ?? "Unknown",
            CreatedAt = item.CreatedAt, UpdatedAt = item.UpdatedAt, Version = item.Version,
            LikeCount = item.Likes.Count, UserHasLiked = userId != null && item.Likes.Any(l => l.UserId == userId),
            CanEdit = canEdit,
            FieldValues = item.FieldValues.Select(fv => new FieldValueDisplayViewModel
            {
                FieldTitle = fv.CustomField.Title, FieldDescription = fv.CustomField.Description,
                FieldType = fv.CustomField.FieldType, StringValue = fv.StringValue,
                NumericValue = fv.NumericValue, BooleanValue = fv.BooleanValue
            }).ToList()
        });
    }

    [Authorize][HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _context.InventoryItems
            .Include(i => i.Inventory).ThenInclude(inv => inv.CustomFields.OrderBy(cf => cf.DisplayOrder))
            .Include(i => i.FieldValues).FirstOrDefaultAsync(i => i.Id == id);
        if (item == null) return NotFound();
        if (!await HasWriteAccess(item.Inventory)) return Forbid();

        return View(new ItemEditViewModel
        {
            Id = item.Id, InventoryId = item.InventoryId, CustomId = item.CustomId, Version = item.Version,
            FieldValues = item.Inventory.CustomFields.Select(cf => {
                var existing = item.FieldValues.FirstOrDefault(fv => fv.CustomFieldId == cf.Id);
                return new FieldValueViewModel { CustomFieldId = cf.Id, StringValue = existing?.StringValue, NumericValue = existing?.NumericValue, BooleanValue = existing?.BooleanValue };
            }).ToList(),
            CustomFields = item.Inventory.CustomFields.Select(cf => new CustomFieldViewModel { Id = cf.Id, Title = cf.Title, Description = cf.Description, FieldType = cf.FieldType, ShowInTable = cf.ShowInTable, DisplayOrder = cf.DisplayOrder }).ToList()
        });
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ItemEditViewModel model)
    {
        var item = await _context.InventoryItems.Include(i => i.Inventory).Include(i => i.FieldValues).FirstOrDefaultAsync(i => i.Id == model.Id);
        if (item == null) return NotFound();
        if (!await HasWriteAccess(item.Inventory)) return Forbid();

        if (item.Version != model.Version)
        { ModelState.AddModelError("", "This item was modified by another user."); return View(model); }

        item.CustomId = model.CustomId; item.UpdatedAt = DateTime.UtcNow; item.Version++;

        _context.ItemFieldValues.RemoveRange(item.FieldValues);
        if (model.FieldValues != null)
        {
            foreach (var fv in model.FieldValues)
            {
                _context.ItemFieldValues.Add(new ItemFieldValue
                { ItemId = item.Id, CustomFieldId = fv.CustomFieldId, StringValue = fv.StringValue, NumericValue = fv.NumericValue, BooleanValue = fv.BooleanValue });
            }
        }

        try { await _context.SaveChangesAsync(); }
        catch (DbUpdateException)
        { ModelState.AddModelError("CustomId", "Duplicate Custom ID or concurrency conflict."); return View(model); }
        return RedirectToAction("Details", "Inventory", new { id = item.InventoryId });
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int inventoryId)
    {
        var item = await _context.InventoryItems.Include(i => i.Inventory).FirstOrDefaultAsync(i => i.Id == id);
        if (item == null) return NotFound();
        if (!await HasWriteAccess(item.Inventory)) return Forbid();
        _context.InventoryItems.Remove(item); await _context.SaveChangesAsync();
        return RedirectToAction("Details", "Inventory", new { id = inventoryId });
    }

    [Authorize][HttpPost]
    public async Task<IActionResult> ToggleLike(int itemId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var existing = await _context.Likes.FirstOrDefaultAsync(l => l.ItemId == itemId && l.UserId == userId);
        if (existing != null) _context.Likes.Remove(existing);
        else _context.Likes.Add(new Like { ItemId = itemId, UserId = userId });
        await _context.SaveChangesAsync();
        var count = await _context.Likes.CountAsync(l => l.ItemId == itemId);
        return Json(new { liked = existing == null, count });
    }
}
