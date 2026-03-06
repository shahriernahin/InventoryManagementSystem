using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models.ViewModels;
using InventoryManagementSystem.Services;

namespace InventoryManagementSystem.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly MarkdownService _markdown;

    public HomeController(ApplicationDbContext context, MarkdownService markdown)
    {
        _context = context;
        _markdown = markdown;
    }

    public async Task<IActionResult> Index()
    {
        var latestInventories = await _context.Inventories
            .Include(i => i.Creator)
            .Include(i => i.Items)
            .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
            .OrderByDescending(i => i.CreatedAt)
            .Take(10)
            .Select(i => new InventoryListViewModel
            {
                Id = i.Id,
                Title = i.Title,
                Description = i.Description,
                ImageUrl = i.ImageUrl,
                Category = i.Category,
                CreatorName = i.Creator.DisplayName ?? i.Creator.Email ?? "Unknown",
                CreatorId = i.CreatorId,
                CreatedAt = i.CreatedAt,
                ItemCount = i.Items.Count,
                Tags = i.InventoryTags.Select(it => it.Tag.Name).ToList()
            })
            .ToListAsync();

        var topInventories = await _context.Inventories
            .Include(i => i.Creator)
            .Include(i => i.Items)
            .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
            .OrderByDescending(i => i.Items.Count)
            .Take(5)
            .Select(i => new InventoryListViewModel
            {
                Id = i.Id,
                Title = i.Title,
                Description = i.Description,
                ImageUrl = i.ImageUrl,
                Category = i.Category,
                CreatorName = i.Creator.DisplayName ?? i.Creator.Email ?? "Unknown",
                CreatorId = i.CreatorId,
                CreatedAt = i.CreatedAt,
                ItemCount = i.Items.Count,
                Tags = i.InventoryTags.Select(it => it.Tag.Name).ToList()
            })
            .ToListAsync();

        var tagCloud = await _context.Tags
            .Include(t => t.InventoryTags)
            .Where(t => t.InventoryTags.Any())
            .Select(t => new TagCloudItem
            {
                Name = t.Name,
                Count = t.InventoryTags.Count
            })
            .OrderByDescending(t => t.Count)
            .Take(50)
            .ToListAsync();

        if (tagCloud.Any())
        {
            var maxCount = tagCloud.Max(t => t.Count);
            var minCount = tagCloud.Min(t => t.Count);
            foreach (var tag in tagCloud)
            {
                tag.Weight = maxCount == minCount ? 3 :
                    (int)Math.Ceiling((double)(tag.Count - minCount) / (maxCount - minCount) * 4) + 1;
            }
        }

        var model = new HomeViewModel
        {
            LatestInventories = latestInventories,
            TopInventories = topInventories,
            TagCloud = tagCloud
        };

        return View(model);
    }

    public async Task<IActionResult> Search(string q)
    {
        if (string.IsNullOrWhiteSpace(q))
            return View(new SearchResultsViewModel { Query = q ?? "" });

        var query = q.ToLower();

        var inventories = await _context.Inventories
            .Include(i => i.Creator)
            .Include(i => i.Items)
            .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
            .Where(i => i.Title.ToLower().Contains(query)
                || (i.Description != null && i.Description.ToLower().Contains(query))
                || i.InventoryTags.Any(it => it.Tag.Name.ToLower().Contains(query)))
            .Select(i => new InventoryListViewModel
            {
                Id = i.Id,
                Title = i.Title,
                Description = i.Description,
                ImageUrl = i.ImageUrl,
                Category = i.Category,
                CreatorName = i.Creator.DisplayName ?? i.Creator.Email ?? "Unknown",
                CreatorId = i.CreatorId,
                CreatedAt = i.CreatedAt,
                ItemCount = i.Items.Count,
                Tags = i.InventoryTags.Select(it => it.Tag.Name).ToList()
            })
            .ToListAsync();

        var items = await _context.InventoryItems
            .Include(ii => ii.Inventory)
            .Include(ii => ii.CreatedBy)
            .Include(ii => ii.FieldValues).ThenInclude(fv => fv.CustomField)
            .Where(ii => ii.CustomId.ToLower().Contains(query)
                || ii.FieldValues.Any(fv => fv.StringValue != null && fv.StringValue.ToLower().Contains(query)))
            .Take(50)
            .Select(ii => new ItemSearchResult
            {
                Id = ii.Id,
                CustomId = ii.CustomId,
                InventoryId = ii.InventoryId,
                InventoryTitle = ii.Inventory.Title,
                CreatedByName = ii.CreatedBy.DisplayName ?? ii.CreatedBy.Email ?? "Unknown"
            })
            .ToListAsync();

        return View(new SearchResultsViewModel { Query = q, Inventories = inventories, Items = items });
    }

    public async Task<IActionResult> TagSearch(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return RedirectToAction(nameof(Index));

        var inventories = await _context.Inventories
            .Include(i => i.Creator)
            .Include(i => i.Items)
            .Include(i => i.InventoryTags).ThenInclude(it => it.Tag)
            .Where(i => i.InventoryTags.Any(it => it.Tag.Name == tag))
            .Select(i => new InventoryListViewModel
            {
                Id = i.Id,
                Title = i.Title,
                Description = i.Description,
                ImageUrl = i.ImageUrl,
                Category = i.Category,
                CreatorName = i.Creator.DisplayName ?? i.Creator.Email ?? "Unknown",
                CreatorId = i.CreatorId,
                CreatedAt = i.CreatedAt,
                ItemCount = i.Items.Count,
                Tags = i.InventoryTags.Select(it => it.Tag.Name).ToList()
            })
            .ToListAsync();

        return View("Search", new SearchResultsViewModel
        {
            Query = $"Tag: {tag}",
            Inventories = inventories,
            Items = new List<ItemSearchResult>()
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
}
