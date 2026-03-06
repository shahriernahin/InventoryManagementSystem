using Microsoft.AspNetCore.Identity;

namespace InventoryManagementSystem.Models;

public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
    public bool IsBlocked { get; set; }
    public string PreferredTheme { get; set; } = "light";
    public string PreferredLanguage { get; set; } = "en";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Inventory> OwnedInventories { get; set; } = new List<Inventory>();
    public ICollection<InventoryAccess> AccessEntries { get; set; } = new List<InventoryAccess>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Like> Likes { get; set; } = new List<Like>();
}
