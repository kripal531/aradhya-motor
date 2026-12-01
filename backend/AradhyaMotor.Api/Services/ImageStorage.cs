using AradhyaMotor.Api.Infrastructure;
using Microsoft.Extensions.Options;

namespace AradhyaMotor.Api.Services;

public class StorageOptions
{
    /// <summary>Folder for uploaded files. Relative paths are resolved from the app content root.</summary>
    public string UploadsPath { get; set; } = "uploads";
    /// <summary>Public URL prefix the uploads folder is served under.</summary>
    public string PublicPrefix { get; set; } = "/uploads";
    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;
    public int MaxImagesPerListing { get; set; } = 20;
}

public record StoredFile(string StoragePath, string Url, string ContentType, long Size);

public interface IImageStorage
{
    string RootPath { get; }
    Task<StoredFile> SaveVehicleImageAsync(int listingId, IFormFile file, CancellationToken ct);
    void Delete(string storagePath);
}

/// <summary>
/// Saves images on local disk with server-generated names. The file type is decided from the
/// file's own bytes (magic number), never from the client-supplied name or Content-Type.
/// Swap this implementation for S3/Azure Blob in production if needed.
/// </summary>
public class LocalImageStorage : IImageStorage
{
    private readonly StorageOptions _opt;

    public LocalImageStorage(IOptions<StorageOptions> opt, IWebHostEnvironment env)
    {
        _opt = opt.Value;
        RootPath = Path.GetFullPath(Path.IsPathRooted(_opt.UploadsPath)
            ? _opt.UploadsPath
            : Path.Combine(env.ContentRootPath, _opt.UploadsPath));
        Directory.CreateDirectory(RootPath);
    }

    public string RootPath { get; }

    public async Task<StoredFile> SaveVehicleImageAsync(int listingId, IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0)
            throw AppException.BadRequest($"'{SafeName(file.FileName)}' is empty.");
        if (file.Length > _opt.MaxFileSizeBytes)
            throw AppException.BadRequest($"'{SafeName(file.FileName)}' is larger than {_opt.MaxFileSizeBytes / (1024 * 1024)} MB.");

        var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var clientExt = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExt.Contains(clientExt))
            throw AppException.BadRequest($"'{SafeName(file.FileName)}' is not allowed. Use JPG, PNG or WEBP images.");

        var header = new byte[12];
        await using (var s = file.OpenReadStream())
        {
            var read = await s.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
            if (read < header.Length) throw AppException.BadRequest($"'{SafeName(file.FileName)}' is not a valid image.");
        }

        var (ext, contentType) = Sniff(header)
            ?? throw AppException.BadRequest($"'{SafeName(file.FileName)}' is not a valid JPG, PNG or WEBP image.");

        var relativeDir = Path.Combine("vehicles", listingId.ToString());
        var dir = Path.Combine(RootPath, relativeDir);
        Directory.CreateDirectory(dir);

        var name = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(dir, name);
        await using (var target = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
        await using (var source = file.OpenReadStream())
        {
            await source.CopyToAsync(target, ct);
        }

        var storagePath = $"vehicles/{listingId}/{name}";
        return new StoredFile(storagePath, $"{_opt.PublicPrefix.TrimEnd('/')}/{storagePath}", contentType, file.Length);
    }

    public void Delete(string storagePath)
    {
        var full = Path.GetFullPath(Path.Combine(RootPath, storagePath));
        // Never delete outside the uploads root.
        if (!full.StartsWith(RootPath, StringComparison.OrdinalIgnoreCase)) return;
        if (File.Exists(full)) File.Delete(full);
    }

    private static (string ext, string contentType)? Sniff(byte[] h)
    {
        if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return (".jpg", "image/jpeg");
        if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A)
            return (".png", "image/png");
        if (h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P')
            return (".webp", "image/webp");
        return null;
    }

    public static string SafeName(string name)
    {
        var n = Path.GetFileName(name);
        n = new string(n.Where(c => !char.IsControl(c)).ToArray());
        return n.Length > 100 ? n[..100] : n;
    }
}
