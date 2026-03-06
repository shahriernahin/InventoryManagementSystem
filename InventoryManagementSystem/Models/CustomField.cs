using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public enum FieldType
{
    SingleLineText,
    MultiLineText,
    Numeric,
    DocumentLink,
    Boolean
}

public class CustomField
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public FieldType FieldType { get; set; }

    public bool ShowInTable { get; set; } = true;

    public int DisplayOrder { get; set; }

    public int InventoryId { get; set; }
    public Inventory Inventory { get; set; } = null!;

    public ICollection<ItemFieldValue> FieldValues { get; set; } = new List<ItemFieldValue>();
}
