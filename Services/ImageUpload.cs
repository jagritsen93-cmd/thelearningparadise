namespace TheLearningParadise.Services;

/// <summary>Saves user-supplied pictures safely (type, size and real file signature are all checked).</summary>
public static class ImageUpload
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    public static async Task<(string? Url, string? Error)> SaveAsync(IFormFile? file, string webRootPath, string folderName, string prefix, long maxBytes)
    {
        if (file == null || file.Length == 0) return (null, "Choose an image first.");
        if (file.Length > maxBytes) return (null, "The image must be smaller than " + (maxBytes / 1024 / 1024) + " MB.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension)) return (null, "Upload a JPG, PNG or WebP image.");

        var header = new byte[12];
        var read = 0;
        await using (var peek = file.OpenReadStream())
        {
            read = await peek.ReadAsync(header.AsMemory(0, header.Length));
        }
        if (!LooksLikeImage(header, read, extension)) return (null, "That file does not look like a valid image.");

        var folder = Path.Combine(webRootPath, "uploads", folderName);
        Directory.CreateDirectory(folder);
        var name = prefix + "-" + Guid.NewGuid().ToString("N") + extension;
        await using (var output = File.Create(Path.Combine(folder, name)))
        {
            await file.CopyToAsync(output);
        }
        return ("/uploads/" + folderName + "/" + name, null);
    }

    /// <summary>Deletes a file previously saved by <see cref="SaveAsync"/>. Anything outside the folder is ignored.</summary>
    public static void DeleteLocal(string? url, string webRootPath, string folderName)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        var prefix = "/uploads/" + folderName + "/";
        if (!url.StartsWith(prefix, StringComparison.Ordinal)) return;
        var name = Path.GetFileName(url.Substring(prefix.Length));
        if (string.IsNullOrEmpty(name)) return;
        var path = Path.Combine(webRootPath, "uploads", folderName, name);
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // A file that cannot be removed is not worth failing the request for.
        }
    }

    private static bool LooksLikeImage(byte[] h, int length, string extension)
    {
        if (length < 4) return false;
        var jpeg = h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
        var png = length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
        var webp = length >= 12 && h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46
                   && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50;
        return extension switch
        {
            ".jpg" or ".jpeg" => jpeg,
            ".png" => png,
            ".webp" => webp,
            _ => false
        };
    }
}
