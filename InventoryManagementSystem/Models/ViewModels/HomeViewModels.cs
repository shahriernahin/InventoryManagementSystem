namespace InventoryManagementSystem.Models.ViewModels;

public class HomeViewModel
{
    public List<InventoryListViewModel> LatestInventories { get; set; } = new();
    public List<InventoryListViewModel> TopInventories { get; set; } = new();
    public List<TagCloudItem> TagCloud { get; set; } = new();
}

public class TagCloudItem
{
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
    public int Weight { get; set; }
}

public class SearchResultsViewModel
{
    public string Query { get; set; } = string.Empty;
    public List<InventoryListViewModel> Inventories { get; set; } = new();
    public List<ItemSearchResult> Items { get; set; } = new();
}

public class ItemSearchResult
{
    public int Id { get; set; }
    public string CustomId { get; set; } = string.Empty;
    public int InventoryId { get; set; }
    public string InventoryTitle { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
}

public class UserProfileViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Email { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<InventoryListViewModel> OwnedInventories { get; set; } = new();
    public List<InventoryListViewModel> AccessibleInventories { get; set; } = new();
}
