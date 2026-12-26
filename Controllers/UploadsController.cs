using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SchoolBackend.Controllers;

public class UploadSingleRequest
{
    public IFormFile? File { get; set; }
    public string? Folder { get; set; }
}

[ApiController]
[Route("uploads")]
[Authorize]
public class UploadsController : ControllerBase
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".pdf", ".doc", ".docx"
    };

    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public UploadsController(IWebHostEnvironment env, IConfiguration config)
    {
        _env = env;
        _config = config;
    }

    [HttpPost("single")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadSingle([FromForm] UploadSingleRequest request)
    {
        var file = request.File;
        var folder = request.Folder;
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "No file was uploaded." });

        var maxSizeMb = _config.GetValue("Uploads:MaxFileSizeMb", 10);
        if (file.Length > maxSizeMb * 1024 * 1024)
            return BadRequest(new { message = $"File exceeds maximum size of {maxSizeMb} MB." });

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            return BadRequest(new { message = "Unsupported file type." });

        // Sanitize folder path to prevent path traversal
        var safeFolder = SanitizeFolder(folder);
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var uploadRoot = Path.Combine(webRoot, "uploads", safeFolder);
        Directory.CreateDirectory(uploadRoot);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadRoot, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var relativePath = string.IsNullOrEmpty(safeFolder)
            ? $"uploads/{fileName}"
            : $"uploads/{safeFolder.Replace('\\', '/')}/{fileName}";

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var url = $"{baseUrl}/{relativePath}";
        var resourceType = file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            ? "image"
            : "raw";

        return Ok(new
        {
            url,
            publicId = relativePath,
            resourceType,
            bytes = file.Length,
            format = ext.TrimStart('.').ToLowerInvariant(),
            originalName = file.FileName,
            mimeType = file.ContentType
        });
    }

    private static string SanitizeFolder(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            return string.Empty;

        var segments = folder
            .Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Regex.Replace(s, @"[^a-zA-Z0-9_-]", ""))
            .Where(s => !string.IsNullOrEmpty(s))
            .ToArray();

        return Path.Combine(segments);
    }
}
