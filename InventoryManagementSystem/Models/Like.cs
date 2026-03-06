namespace InventoryManagementSystem.Models;

public class Like
{
    public int Id { get; set; }

    public int ItemId { get; set; }
    public InventoryItem Item { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
}
