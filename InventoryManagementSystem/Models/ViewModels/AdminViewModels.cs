namespace InventoryManagementSystem.Models.ViewModels;

public class AdminUserListViewModel
{
    public List<AdminUserViewModel> Users { get; set; } = new();
}

public class AdminUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Email { get; set; }
    public bool IsBlocked { get; set; }
    public bool IsAdmin { get; set; }
    public DateTime CreatedAt { get; set; }
}
