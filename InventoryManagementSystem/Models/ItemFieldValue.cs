namespace InventoryManagementSystem.Models;

public class ItemFieldValue
{
    public int Id { get; set; }

    public int ItemId { get; set; }
    public InventoryItem Item { get; set; } = null!;

    public int CustomFieldId { get; set; }
    public CustomField CustomField { get; set; } = null!;

    public string? StringValue { get; set; }
    public decimal? NumericValue { get; set; }
    public bool? BooleanValue { get; set; }
}
