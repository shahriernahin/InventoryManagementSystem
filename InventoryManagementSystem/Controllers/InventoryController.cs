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

public class InventoryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly MarkdownService _markdown;
    private readonly CloudinaryService _cloudinary;
    private readonly CustomIdGenerator _idGenerator;

    public InventoryController(ApplicationDbContext context, UserManager<ApplicationUser> userManager,
        MarkdownService markdown, CloudinaryService cloudinary, CustomIdGenerator idGenerator)
    {
        _context = context; _userManager = userManager; _markdown = markdown;
        _cloudinary = cloudinary; _idGenerator = idGenerator;
    }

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

    private async Task<bool> IsOwnerOrAdmin(Inventory inventory)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return false;
        if (inventory.CreatorId == userId) return true;
        return await IsAdmin();
    }

    public async Task<IActionResult> Details(int id, string? tab = null)
    {
        var inventory = await _context.Inventories
            .Include(i => i.Creator)
            .Include(i => i.CustomFields.OrderBy(cf => cf.DisplayOrder))
            .Include(i => i.CustomIdElements.OrderBy(e => e.DisplayOrder))
            .Include(i => i.Items).ThenInclude(item => item.CreatedBy)
            .Include(i => i.Items).ThenInclude(item => item.Likes)
            .Include(i => i.Items).ThenInclude(item => item.FieldValues).ThenInclude(fv => fv.CustomField)
            .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
            .Include(i => i.Comments.OrderBy(c => c.CreatedAt)).ThenInclude(c => c.Author)
            .Include(i => i.AccessEntries).ThenInclude(ae => ae.User)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (inventory == null) return NotFound();
        var isOwner = await IsOwnerOrAdmin(inventory);
        var canWrite = await HasWriteAccess(inventory);
        var visibleFields = inventory.CustomFields.Where(cf => cf.ShowInTable).OrderBy(cf => cf.DisplayOrder).ToList();

        var model = new InventoryDetailsViewModel
        {
            Id = inventory.Id, Title = inventory.Title, Description = inventory.Description,
            DescriptionHtml = _markdown.ToHtml(inventory.Description),
            Category = inventory.Category, ImageUrl = inventory.ImageUrl,
            IsPublic = inventory.IsPublic, CreatorId = inventory.CreatorId,
            CreatorName = inventory.Creator.DisplayName ?? inventory.Creator.Email ?? "Unknown",
            CreatedAt = inventory.CreatedAt, Version = inventory.Version,
            ItemCount = inventory.Items.Count, CanEdit = isOwner, CanAddItems = canWrite, IsOwner = isOwner,
            Tags = inventory.InventoryTags.Select(it => it.Tag.Name).ToList(),
            CustomFields = inventory.CustomFields.Select(cf => new CustomFieldViewModel
            {
                Id = cf.Id, Title = cf.Title, Description = cf.Description,
                FieldType = cf.FieldType, ShowInTable = cf.ShowInTable, DisplayOrder = cf.DisplayOrder
            }).ToList(),
            CustomIdElements = inventory.CustomIdElements.Select(e => new CustomIdElementViewModel
            {
                Id = e.Id, ElementType = e.ElementType, FixedTextValue = e.FixedTextValue,
                Format = e.Format, UseLeadingZeros = e.UseLeadingZeros, DisplayOrder = e.DisplayOrder
            }).ToList(),
            Items = inventory.Items.Select(item => new ItemListViewModel
            {
                Id = item.Id, CustomId = item.CustomId,
                CreatedByName = item.CreatedBy.DisplayName ?? item.CreatedBy.Email ?? "Unknown",
                CreatedAt = item.CreatedAt, LikeCount = item.Likes.Count,
                VisibleFieldValues = visibleFields.ToDictionary(cf => cf.Title, cf => {
                    var fv = item.FieldValues.FirstOrDefault(v => v.CustomFieldId == cf.Id);
                    if (fv == null) return (string?)null;
                    if (fv.BooleanValue.HasValue) return fv.BooleanValue.Value ? "Yes" : "No";
                    if (fv.NumericValue.HasValue) return fv.NumericValue.Value.ToString("G");
                    return fv.StringValue;
                })
            }).ToList(),
            Comments = inventory.Comments.Select(c => new CommentViewModel
            {
                Id = c.Id, Content = c.Content, ContentHtml = _markdown.ToHtml(c.Content),
                AuthorId = c.AuthorId, AuthorName = c.Author.DisplayName ?? c.Author.Email ?? "Unknown",
                CreatedAt = c.CreatedAt
            }).ToList(),
            AccessEntries = inventory.AccessEntries.Select(ae => new AccessEntryViewModel
            {
                Id = ae.Id, UserId = ae.UserId, UserName = ae.User.DisplayName ?? "Unknown",
                Email = ae.User.Email ?? ""
            }).ToList()
        };

        model.Stats = new InventoryStatsViewModel { TotalItems = inventory.Items.Count };
        foreach (var field in inventory.CustomFields.Where(cf => cf.FieldType == FieldType.Numeric))
        {
            var values = inventory.Items
                .SelectMany(item => item.FieldValues.Where(fv => fv.CustomFieldId == field.Id && fv.NumericValue.HasValue))
                .Select(fv => fv.NumericValue!.Value).ToList();
            if (values.Any())
                model.Stats.NumericStats[field.Title] = new NumericFieldStats { Min = values.Min(), Max = values.Max(), Average = values.Average() };
        }
        foreach (var field in inventory.CustomFields.Where(cf => cf.FieldType == FieldType.SingleLineText))
        {
            var freqs = inventory.Items
                .SelectMany(item => item.FieldValues.Where(fv => fv.CustomFieldId == field.Id && !string.IsNullOrEmpty(fv.StringValue)))
                .GroupBy(fv => fv.StringValue!).Select(g => new StringFrequency { Value = g.Key, Count = g.Count() })
                .OrderByDescending(f => f.Count).Take(10).ToList();
            if (freqs.Any()) model.Stats.StringFrequencies[field.Title] = freqs;
        }

        ViewData["ActiveTab"] = tab ?? "items";
        return View(model);
    }

    [Authorize][HttpGet]
    public IActionResult Create() => View(new InventoryCreateViewModel());

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InventoryCreateViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var inventory = new Inventory { Title = model.Title, Description = model.Description, Category = model.Category, IsPublic = model.IsPublic, CreatorId = userId };
        _context.Inventories.Add(inventory);
        await _context.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(model.Tags))
        {
            foreach (var tagName in model.Tags.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).Where(t => !string.IsNullOrEmpty(t)).Distinct())
            {
                var tag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == tagName) ?? new Tag { Name = tagName };
                if (tag.Id == 0) { _context.Tags.Add(tag); await _context.SaveChangesAsync(); }
                _context.InventoryTags.Add(new InventoryTag { InventoryId = inventory.Id, TagId = tag.Id });
            }
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Details), new { id = inventory.Id });
    }

    [Authorize][HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var inventory = await _context.Inventories
            .Include(i => i.CustomFields.OrderBy(cf => cf.DisplayOrder))
            .Include(i => i.CustomIdElements.OrderBy(e => e.DisplayOrder))
            .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
            .Include(i => i.AccessEntries).ThenInclude(ae => ae.User)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();

        return View(new InventoryEditViewModel
        {
            Id = inventory.Id, Title = inventory.Title, Description = inventory.Description,
            Category = inventory.Category, ImageUrl = inventory.ImageUrl, IsPublic = inventory.IsPublic,
            Version = inventory.Version,
            Tags = string.Join(", ", inventory.InventoryTags.Select(it => it.Tag.Name)),
            CustomFields = inventory.CustomFields.Select(cf => new CustomFieldViewModel { Id = cf.Id, Title = cf.Title, Description = cf.Description, FieldType = cf.FieldType, ShowInTable = cf.ShowInTable, DisplayOrder = cf.DisplayOrder }).ToList(),
            CustomIdElements = inventory.CustomIdElements.Select(e => new CustomIdElementViewModel { Id = e.Id, ElementType = e.ElementType, FixedTextValue = e.FixedTextValue, Format = e.Format, UseLeadingZeros = e.UseLeadingZeros, DisplayOrder = e.DisplayOrder }).ToList(),
            AccessEntries = inventory.AccessEntries.Select(ae => new AccessEntryViewModel { Id = ae.Id, UserId = ae.UserId, UserName = ae.User.DisplayName ?? "Unknown", Email = ae.User.Email ?? "" }).ToList()
        });
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(InventoryEditViewModel model)
    {
        var inventory = await _context.Inventories.Include(i => i.InventoryTags).FirstOrDefaultAsync(i => i.Id == model.Id);
        if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        if (inventory.Version != model.Version) { ModelState.AddModelError("", "Modified by another user. Refresh and try again."); return View(model); }

        inventory.Title = model.Title; inventory.Description = model.Description;
        inventory.Category = model.Category; inventory.IsPublic = model.IsPublic;
        inventory.UpdatedAt = DateTime.UtcNow; inventory.Version++;

        _context.InventoryTags.RemoveRange(inventory.InventoryTags);
        if (!string.IsNullOrWhiteSpace(model.Tags))
        {
            foreach (var tagName in model.Tags.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).Where(t => !string.IsNullOrEmpty(t)).Distinct())
            {
                var tag = await _context.Tags.FirstOrDefaultAsync(t => t.Name == tagName) ?? new Tag { Name = tagName };
                if (tag.Id == 0) { _context.Tags.Add(tag); await _context.SaveChangesAsync(); }
                _context.InventoryTags.Add(new InventoryTag { InventoryId = inventory.Id, TagId = tag.Id });
            }
        }
        try { await _context.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { ModelState.AddModelError("", "Concurrency conflict."); return View(model); }
        return RedirectToAction(nameof(Details), new { id = inventory.Id });
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var inventory = await _context.Inventories.FindAsync(id);
        if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        _context.Inventories.Remove(inventory); await _context.SaveChangesAsync();
        return RedirectToAction("Profile", "Account");
    }

    [Authorize][HttpPost]
    public async Task<IActionResult> UploadImage(int id, IFormFile image)
    {
        var inventory = await _context.Inventories.FindAsync(id);
        if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        var url = await _cloudinary.UploadImageAsync(image);
        if (url != null) { inventory.ImageUrl = url; inventory.UpdatedAt = DateTime.UtcNow; await _context.SaveChangesAsync(); }
        return RedirectToAction(nameof(Edit), new { id });
    }

    [Authorize][HttpPost]
    public async Task<IActionResult> AutoSave([FromBody] AutoSaveRequest request)
    {
        var inventory = await _context.Inventories.FindAsync(request.Id);
        if (inventory == null) return Json(new AutoSaveResponse { Success = false, Error = "Not found" });
        if (!await IsOwnerOrAdmin(inventory)) return Json(new AutoSaveResponse { Success = false, Error = "Forbidden" });
        if (inventory.Version != request.Version) return Json(new AutoSaveResponse { Success = false, Error = "Version conflict.", NewVersion = inventory.Version });
        inventory.Title = request.Title; inventory.Description = request.Description;
        inventory.Category = request.Category; inventory.IsPublic = request.IsPublic;
        inventory.UpdatedAt = DateTime.UtcNow; inventory.Version++;
        try { await _context.SaveChangesAsync(); return Json(new AutoSaveResponse { Success = true, NewVersion = inventory.Version }); }
        catch (DbUpdateConcurrencyException) { return Json(new AutoSaveResponse { Success = false, Error = "Concurrency conflict." }); }
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> AddField(int inventoryId, string title, string? description, FieldType fieldType, bool showInTable)
    {
        var inventory = await _context.Inventories.Include(i => i.CustomFields).FirstOrDefaultAsync(i => i.Id == inventoryId);
        if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        if (inventory.CustomFields.Count(cf => cf.FieldType == fieldType) >= 3) { TempData["Error"] = $"Maximum of 3 {fieldType} fields."; return RedirectToAction(nameof(Edit), new { id = inventoryId }); }
        var maxOrder = inventory.CustomFields.Any() ? inventory.CustomFields.Max(cf => cf.DisplayOrder) : 0;
        _context.CustomFields.Add(new CustomField { Title = title, Description = description, FieldType = fieldType, ShowInTable = showInTable, DisplayOrder = maxOrder + 1, InventoryId = inventoryId });
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Edit), new { id = inventoryId });
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteField(int fieldId, int inventoryId)
    {
        var field = await _context.CustomFields.FindAsync(fieldId); if (field == null) return NotFound();
        var inventory = await _context.Inventories.FindAsync(inventoryId); if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        _context.CustomFields.Remove(field); await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Edit), new { id = inventoryId });
    }

    [Authorize][HttpPost]
    public async Task<IActionResult> ReorderFields([FromBody] List<int> fieldIds, int inventoryId)
    {
        var inventory = await _context.Inventories.FindAsync(inventoryId); if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        for (int i = 0; i < fieldIds.Count; i++) { var f = await _context.CustomFields.FindAsync(fieldIds[i]); if (f != null) f.DisplayOrder = i; }
        await _context.SaveChangesAsync(); return Ok();
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> AddIdElement(int inventoryId, IdElementType elementType, string? fixedTextValue, string? format, bool useLeadingZeros)
    {
        var inventory = await _context.Inventories.Include(i => i.CustomIdElements).FirstOrDefaultAsync(i => i.Id == inventoryId);
        if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        if (inventory.CustomIdElements.Count >= 10) { TempData["Error"] = "Maximum of 10 ID elements."; return RedirectToAction(nameof(Edit), new { id = inventoryId }); }
        var maxOrder = inventory.CustomIdElements.Any() ? inventory.CustomIdElements.Max(e => e.DisplayOrder) : 0;
        _context.CustomIdElements.Add(new CustomIdElement { ElementType = elementType, FixedTextValue = fixedTextValue, Format = format, UseLeadingZeros = useLeadingZeros, DisplayOrder = maxOrder + 1, InventoryId = inventoryId });
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Edit), new { id = inventoryId });
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteIdElement(int elementId, int inventoryId)
    {
        var el = await _context.CustomIdElements.FindAsync(elementId); if (el == null) return NotFound();
        var inventory = await _context.Inventories.FindAsync(inventoryId); if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        _context.CustomIdElements.Remove(el); await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Edit), new { id = inventoryId });
    }

    [Authorize][HttpPost]
    public async Task<IActionResult> ReorderIdElements([FromBody] List<int> elementIds, int inventoryId)
    {
        var inventory = await _context.Inventories.FindAsync(inventoryId); if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        for (int i = 0; i < elementIds.Count; i++) { var el = await _context.CustomIdElements.FindAsync(elementIds[i]); if (el != null) el.DisplayOrder = i; }
        await _context.SaveChangesAsync(); return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> PreviewId(int inventoryId)
    {
        var elements = await _context.CustomIdElements.Where(e => e.InventoryId == inventoryId).OrderBy(e => e.DisplayOrder).ToListAsync();
        return Json(new { preview = _idGenerator.GeneratePreview(elements) });
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAccess(int inventoryId, string userIdentifier)
    {
        var inventory = await _context.Inventories.FindAsync(inventoryId); if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        var user = await _userManager.FindByEmailAsync(userIdentifier) ?? await _userManager.FindByNameAsync(userIdentifier);
        if (user == null) { TempData["Error"] = "User not found."; return RedirectToAction(nameof(Edit), new { id = inventoryId }); }
        if (!await _context.InventoryAccesses.AnyAsync(ia => ia.InventoryId == inventoryId && ia.UserId == user.Id))
        { _context.InventoryAccesses.Add(new InventoryAccess { InventoryId = inventoryId, UserId = user.Id }); await _context.SaveChangesAsync(); }
        return RedirectToAction(nameof(Edit), new { id = inventoryId });
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAccess(int accessId, int inventoryId)
    {
        var access = await _context.InventoryAccesses.FindAsync(accessId); if (access == null) return NotFound();
        var inventory = await _context.Inventories.FindAsync(inventoryId); if (inventory == null) return NotFound();
        if (!await IsOwnerOrAdmin(inventory)) return Forbid();
        _context.InventoryAccesses.Remove(access); await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Edit), new { id = inventoryId });
    }

    [Authorize][HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int inventoryId, string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return RedirectToAction(nameof(Details), new { id = inventoryId, tab = "discussion" });
        _context.Comments.Add(new Comment { Content = content, InventoryId = inventoryId, AuthorId = User.FindFirstValue(ClaimTypes.NameIdentifier)! });
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = inventoryId, tab = "discussion" });
    }

    [HttpGet]
    public async Task<IActionResult> GetComments(int inventoryId, DateTime? after)
    {
        var query = _context.Comments.Include(c => c.Author).Where(c => c.InventoryId == inventoryId);
        if (after.HasValue) query = query.Where(c => c.CreatedAt > after.Value);
        var comments = await query.OrderBy(c => c.CreatedAt).Select(c => new CommentViewModel
        { Id = c.Id, Content = c.Content, ContentHtml = _markdown.ToHtml(c.Content), AuthorId = c.AuthorId, AuthorName = c.Author.DisplayName ?? c.Author.Email ?? "Unknown", CreatedAt = c.CreatedAt }).ToListAsync();
        return Json(comments);
    }

    [HttpGet]
    public async Task<IActionResult> SearchTags(string term)
    {
        if (string.IsNullOrWhiteSpace(term)) return Json(Array.Empty<string>());
        return Json(await _context.Tags.Where(t => t.Name.ToLower().StartsWith(term.ToLower())).Take(10).Select(t => t.Name).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> SearchUsers(string term)
    {
        if (string.IsNullOrWhiteSpace(term)) return Json(Array.Empty<object>());
        return Json(await _context.Users.Where(u => (u.DisplayName != null && u.DisplayName.ToLower().Contains(term.ToLower())) || (u.Email != null && u.Email.ToLower().Contains(term.ToLower()))).Take(10).Select(u => new { u.Id, Name = u.DisplayName ?? u.Email, u.Email }).ToListAsync());
    }
}
