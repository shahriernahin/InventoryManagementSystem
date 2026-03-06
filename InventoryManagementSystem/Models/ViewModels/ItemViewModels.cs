using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models.ViewModels;

public class ItemCreateViewModel
{
    public int InventoryId { get; set; }

    public string? CustomId { get; set; }

    public List<FieldValueViewModel> FieldValues { get; set; } = new();
}

public class ItemEditViewModel
{
    public int Id { get; set; }
    public int InventoryId { get; set; }

    [Required]
    public string CustomId { get; set; } = string.Empty;

    public int Version { get; set; }

    public List<FieldValueViewModel> FieldValues { get; set; } = new();
    public List<CustomFieldViewModel> CustomFields { get; set; } = new();
}

public class ItemDetailsViewModel
{
    public int Id { get; set; }
    public string CustomId { get; set; } = string.Empty;
    public int InventoryId { get; set; }
    public string InventoryTitle { get; set; } = string.Empty;
    public string CreatedById { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int Version { get; set; }
    public int LikeCount { get; set; }
    public bool UserHasLiked { get; set; }
    public bool CanEdit { get; set; }

    public List<FieldValueDisplayViewModel> FieldValues { get; set; } = new();
}

public class ItemListViewModel
{
    public int Id { get; set; }
    public string CustomId { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int LikeCount { get; set; }
    public Dictionary<string, string?> VisibleFieldValues { get; set; } = new();
}

public class FieldValueViewModel
{
    public int CustomFieldId { get; set; }
    public string? StringValue { get; set; }
    public decimal? NumericValue { get; set; }
    public bool? BooleanValue { get; set; }
}

public class FieldValueDisplayViewModel
{
    public string FieldTitle { get; set; } = string.Empty;
    public string? FieldDescription { get; set; }
    public FieldType FieldType { get; set; }
    public string? StringValue { get; set; }
    public decimal? NumericValue { get; set; }
    public bool? BooleanValue { get; set; }
}
