using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public enum InventoryCategory
{
    Equipment,
    Furniture,
    Book,
    Other
}

public class Inventory
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public InventoryCategory Category { get; set; } = InventoryCategory.Other;

    public string? ImageUrl { get; set; }

    public bool IsPublic { get; set; }

    [Required]
    public string CreatorId { get; set; } = string.Empty;
    public ApplicationUser Creator { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [ConcurrencyCheck]
    public int Version { get; set; } = 1;

    public ICollection<CustomField> CustomFields { get; set; } = new List<CustomField>();
    public ICollection<CustomIdElement> CustomIdElements { get; set; } = new List<CustomIdElement>();
    public ICollection<InventoryItem> Items { get; set; } = new List<InventoryItem>();
    public ICollection<InventoryTag> InventoryTags { get; set; } = new List<InventoryTag>();
    public ICollection<InventoryAccess> AccessEntries { get; set; } = new List<InventoryAccess>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
