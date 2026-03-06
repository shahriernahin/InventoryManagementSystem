using CloudinaryDotNet;
using CloudinaryDotNet.Actions;

namespace InventoryManagementSystem.Services;

public class CloudinaryService
{
    private readonly Cloudinary? _cloudinary;
    private readonly ILogger<CloudinaryService> _logger;

    public CloudinaryService(IConfiguration configuration, ILogger<CloudinaryService> logger)
    {
        _logger = logger;

        var cloudName = configuration["Authentication:Cloudinary:CloudName"];
        var apiKey = configuration["Authentication:Cloudinary:ApiKey"];
        var apiSecret = configuration["Authentication:Cloudinary:ApiSecret"];

        if (!string.IsNullOrEmpty(cloudName) && cloudName != "your-cloud-name"
            && !string.IsNullOrEmpty(apiKey) && apiKey != "your-api-key")
        {
            var account = new Account(cloudName, apiKey, apiSecret);
            _cloudinary = new Cloudinary(account);
        }
        else
        {
            _logger.LogWarning("Cloudinary is not configured. Image uploads will be disabled.");
        }
    }

    public async Task<string?> UploadImageAsync(IFormFile file)
    {
        if (_cloudinary == null)
        {
            _logger.LogWarning("Cloudinary not configured, cannot upload image.");
            return null;
        }

        await using var stream = file.OpenReadStream();
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(file.FileName, stream),
            Folder = "inventory-management"
        };

        var result = await _cloudinary.UploadAsync(uploadParams);

        if (result.StatusCode == System.Net.HttpStatusCode.OK)
        {
            return result.SecureUrl.ToString();
        }

        _logger.LogError("Cloudinary upload failed: {Error}", result.Error?.Message);
        return null;
    }
}
