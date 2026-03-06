using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public class Comment
{
    public int Id { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    public int InventoryId { get; set; }
    public Inventory Inventory { get; set; } = null!;

    [Required]
    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser Author { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
