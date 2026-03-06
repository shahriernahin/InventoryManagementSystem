using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models.ViewModels;

public class InventoryCreateViewModel
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public InventoryCategory Category { get; set; } = InventoryCategory.Other;

    public bool IsPublic { get; set; }

    public string? Tags { get; set; }
}

public class InventoryEditViewModel
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public InventoryCategory Category { get; set; }

    public string? ImageUrl { get; set; }

    public bool IsPublic { get; set; }

    public int Version { get; set; }

    public string? Tags { get; set; }

    public List<CustomFieldViewModel> CustomFields { get; set; } = new();
    public List<CustomIdElementViewModel> CustomIdElements { get; set; } = new();
    public List<AccessEntryViewModel> AccessEntries { get; set; } = new();
}

public class InventoryDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? DescriptionHtml { get; set; }
    public InventoryCategory Category { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsPublic { get; set; }
    public string CreatorId { get; set; } = string.Empty;
    public string CreatorName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int Version { get; set; }
    public int ItemCount { get; set; }

    public bool CanEdit { get; set; }
    public bool CanAddItems { get; set; }
    public bool IsOwner { get; set; }

    public List<string> Tags { get; set; } = new();
    public List<CustomFieldViewModel> CustomFields { get; set; } = new();
    public List<CustomIdElementViewModel> CustomIdElements { get; set; } = new();
    public List<ItemListViewModel> Items { get; set; } = new();
    public List<CommentViewModel> Comments { get; set; } = new();
    public List<AccessEntryViewModel> AccessEntries { get; set; } = new();
    public InventoryStatsViewModel? Stats { get; set; }
}

public class InventoryListViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public InventoryCategory Category { get; set; }
    public string CreatorName { get; set; } = string.Empty;
    public string CreatorId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int ItemCount { get; set; }
    public List<string> Tags { get; set; } = new();
}

public class InventoryStatsViewModel
{
    public int TotalItems { get; set; }
    public Dictionary<string, NumericFieldStats> NumericStats { get; set; } = new();
    public Dictionary<string, List<StringFrequency>> StringFrequencies { get; set; } = new();
}

public class NumericFieldStats
{
    public decimal? Min { get; set; }
    public decimal? Max { get; set; }
    public decimal? Average { get; set; }
}

public class StringFrequency
{
    public string Value { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class CustomFieldViewModel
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
}

public class CustomIdElementViewModel
{
    public int Id { get; set; }
    public IdElementType ElementType { get; set; }
    public string? FixedTextValue { get; set; }
    public string? Format { get; set; }
    public bool UseLeadingZeros { get; set; }
    public int DisplayOrder { get; set; }
}

public class AccessEntryViewModel
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class CommentViewModel
{
    public int Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public string ContentHtml { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AutoSaveRequest
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public InventoryCategory Category { get; set; }
    public bool IsPublic { get; set; }
    public int Version { get; set; }
}

public class AutoSaveResponse
{
    public bool Success { get; set; }
    public int NewVersion { get; set; }
    public string? Error { get; set; }
}
