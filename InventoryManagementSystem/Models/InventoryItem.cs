using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public class InventoryItem
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string CustomId { get; set; } = string.Empty;

    public int InventoryId { get; set; }
    public Inventory Inventory { get; set; } = null!;

    [Required]
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser CreatedBy { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [ConcurrencyCheck]
    public int Version { get; set; } = 1;

    public ICollection<ItemFieldValue> FieldValues { get; set; } = new List<ItemFieldValue>();
    public ICollection<Like> Likes { get; set; } = new List<Like>();
}
