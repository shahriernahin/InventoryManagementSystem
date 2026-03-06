using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public enum IdElementType
{
    FixedText,
    Random20Bit,
    Random32Bit,
    Random6Digit,
    Random9Digit,
    Guid,
    DateTime,
    Sequence
}

public class CustomIdElement
{
    public int Id { get; set; }

    public IdElementType ElementType { get; set; }

    [MaxLength(200)]
    public string? FixedTextValue { get; set; }

    [MaxLength(50)]
    public string? Format { get; set; }

    public bool UseLeadingZeros { get; set; }

    public int DisplayOrder { get; set; }

    public int InventoryId { get; set; }
    public Inventory Inventory { get; set; } = null!;
}
