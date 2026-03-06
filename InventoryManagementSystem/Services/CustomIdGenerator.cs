using InventoryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;

namespace InventoryManagementSystem.Services;

public class CustomIdGenerator
{
    private readonly ApplicationDbContext _context;
    private static readonly Random _random = new();

    public CustomIdGenerator(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<string> GenerateIdAsync(int inventoryId)
    {
        var elements = await _context.CustomIdElements
            .Where(e => e.InventoryId == inventoryId)
            .OrderBy(e => e.DisplayOrder)
            .ToListAsync();

        if (!elements.Any())
        {
            // Default: use a GUID if no custom ID format is defined
            return Guid.NewGuid().ToString("N")[..12].ToUpper();
        }

        var parts = new List<string>();
        foreach (var element in elements)
        {
            parts.Add(await GenerateElementValueAsync(element, inventoryId));
        }

        return string.Join("", parts);
    }

    private async Task<string> GenerateElementValueAsync(CustomIdElement element, int inventoryId)
    {
        switch (element.ElementType)
        {
            case IdElementType.FixedText:
                return element.FixedTextValue ?? "";

            case IdElementType.Random20Bit:
                var val20 = _random.Next(0, 1 << 20); // 0 to 1048575
                return element.UseLeadingZeros
                    ? val20.ToString("D7")
                    : val20.ToString();

            case IdElementType.Random32Bit:
                var val32 = _random.Next(0, int.MaxValue);
                return element.UseLeadingZeros
                    ? val32.ToString("D10")
                    : val32.ToString();

            case IdElementType.Random6Digit:
                var val6 = _random.Next(0, 1000000);
                return element.UseLeadingZeros
                    ? val6.ToString("D6")
                    : val6.ToString();

            case IdElementType.Random9Digit:
                var val9 = _random.Next(0, 1000000000);
                return element.UseLeadingZeros
                    ? val9.ToString("D9")
                    : val9.ToString();

            case IdElementType.Guid:
                var guid = Guid.NewGuid();
                return string.IsNullOrEmpty(element.Format)
                    ? guid.ToString("N")
                    : guid.ToString(element.Format);

            case IdElementType.DateTime:
                var now = DateTime.UtcNow;
                return string.IsNullOrEmpty(element.Format)
                    ? now.ToString("yyyyMMddHHmmss")
                    : now.ToString(element.Format);

            case IdElementType.Sequence:
                var maxSeq = await _context.InventoryItems
                    .Where(i => i.InventoryId == inventoryId)
                    .Select(i => (int?)i.Id)
                    .MaxAsync() ?? 0;
                var nextSeq = maxSeq + 1;
                return element.UseLeadingZeros
                    ? nextSeq.ToString("D6")
                    : nextSeq.ToString();

            default:
                return "";
        }
    }

    public string GeneratePreview(List<CustomIdElement> elements)
    {
        var parts = new List<string>();
        foreach (var element in elements)
        {
            parts.Add(GeneratePreviewElement(element));
        }
        return string.Join("", parts);
    }

    private string GeneratePreviewElement(CustomIdElement element)
    {
        switch (element.ElementType)
        {
            case IdElementType.FixedText:
                return element.FixedTextValue ?? "";
            case IdElementType.Random20Bit:
                return element.UseLeadingZeros ? "0042531" : "42531";
            case IdElementType.Random32Bit:
                return element.UseLeadingZeros ? "0001234567" : "1234567";
            case IdElementType.Random6Digit:
                return element.UseLeadingZeros ? "007842" : "7842";
            case IdElementType.Random9Digit:
                return element.UseLeadingZeros ? "000123456" : "123456";
            case IdElementType.Guid:
                return "a1b2c3d4e5f6";
            case IdElementType.DateTime:
                var format = string.IsNullOrEmpty(element.Format) ? "yyyyMMddHHmmss" : element.Format;
                return DateTime.UtcNow.ToString(format);
            case IdElementType.Sequence:
                return element.UseLeadingZeros ? "000001" : "1";
            default:
                return "";
        }
    }
}
