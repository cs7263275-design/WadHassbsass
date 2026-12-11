using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace WadHasabo.RealEstate.Services;

public interface IFileStorage
{
    Task<string> SaveImage(IFormFile file);
    Task<(string Path, string ContentType)> SaveDocument(IFormFile file);
    Task<Stream> OpenDocument(string path);
    Task<string> SaveVideo(IFormFile file);
}

public class LocalFileStorage(IWebHostEnvironment env) : IFileStorage
{
    private static readonly HashSet<string> AllowedImageTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];

    private static readonly Dictionary<string, string[]> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = [".jpg", ".jpeg"],
        ["image/png"] = [".png"],
        ["image/webp"] = [".webp"]
    };

    public async Task<string> SaveImage(IFormFile file)
    {
        if (file is null ||
            file.Length == 0 ||
            file.Length > 8 * 1024 * 1024 ||
            !AllowedImageTypes.Contains(file.ContentType))
            throw new InvalidOperationException("صيغة أو حجم صورة غير مسموح");

        var ext = Path.GetExtension(file.FileName);
        if (!AllowedImageExtensions.TryGetValue(file.ContentType, out var validExts) ||
            !validExts.Contains(ext, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("امتداد الصورة غير متطابق مع نوع الملف المسموح");

        using var s = file.OpenReadStream();
        var header = new byte[12];
        var n = await s.ReadAsync(header);

        bool valid =
            (file.ContentType == "image/png" && n >= 8 &&
             header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47) ||
            (file.ContentType == "image/jpeg" && n >= 3 &&
             header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) ||
            (file.ContentType == "image/webp" && n >= 12 &&
             Encoding.ASCII.GetString(header, 0, 4) == "RIFF" &&
             Encoding.ASCII.GetString(header, 8, 4) == "WEBP");

        if (!valid)
            throw new InvalidOperationException("محتوى الصورة غير صالح");

        s.Position = 0;

        var safeExt = file.ContentType == "image/png"
            ? ".png"
            : file.ContentType == "image/webp"
                ? ".webp"
                : ".jpg";

        var folder = Path.Combine(env.WebRootPath, "uploads", "properties");
        Directory.CreateDirectory(folder);

        var name = Guid.NewGuid().ToString("N") + safeExt;

        await using var target = File.Create(Path.Combine(folder, name));
        await s.CopyToAsync(target);

        return "/uploads/properties/" + name;
    }

    public async Task<(string Path, string ContentType)> SaveDocument(IFormFile file)
    {
        if (file is null ||
            file.Length == 0 ||
            file.Length > 12 * 1024 * 1024 ||
            !string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("يسمح فقط بملفات PDF حتى 12 ميجابايت");

        using var input = file.OpenReadStream();
        var magic = new byte[5];

        if (await input.ReadAsync(magic) != 5 ||
            Encoding.ASCII.GetString(magic) != "%PDF-")
            throw new InvalidOperationException("ملف غير صالح");

        input.Position = 0;

        var folder = Path.Combine(env.ContentRootPath, "PrivateDocuments");
        Directory.CreateDirectory(folder);

        var name = Guid.NewGuid().ToString("N") + ".pdf";

        await using var output = File.Create(Path.Combine(folder, name));
        await input.CopyToAsync(output);

        return (name, "application/pdf");
    }

    public Task<Stream> OpenDocument(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new FileNotFoundException("المستند غير موجود");

        var safeFileName = Path.GetFileName(path);
        if (string.IsNullOrWhiteSpace(safeFileName))
            throw new FileNotFoundException("المستند غير موجود");

        var privateRoot = Path.GetFullPath(Path.Combine(env.ContentRootPath, "PrivateDocuments"));
        var fullFilePath = Path.GetFullPath(Path.Combine(privateRoot, safeFileName));

        if (!fullFilePath.StartsWith(privateRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("مسار المستند غير مسموح");

        if (!File.Exists(fullFilePath))
            throw new FileNotFoundException("ملف المستند غير موجود على الخادم");

        Stream stream = new FileStream(
            fullFilePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read);

        return Task.FromResult(stream);
    }

    public async Task<string> SaveVideo(IFormFile file)
    {
        const long maxSize = 100L * 1024 * 1024;

        if (file is null ||
            file.Length == 0 ||
            file.Length > maxSize)
            throw new InvalidOperationException(
                "حجم الفيديو يجب ألا يتجاوز 100 ميجابايت");

        if (!string.Equals(file.ContentType, "video/mp4", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                Path.GetExtension(file.FileName),
                ".mp4",
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "يسمح فقط بفيديوهات MP4");

        using var input = file.OpenReadStream();

        if (input.Length < 12)
            throw new InvalidOperationException(
                "محتوى الفيديو غير صالح");

        var header = new byte[12];
        await input.ReadExactlyAsync(header);

        if (Encoding.ASCII.GetString(header, 4, 4) != "ftyp")
            throw new InvalidOperationException(
                "محتوى الفيديو غير صالح");

        input.Position = 0;

        var folder = Path.Combine(
            env.WebRootPath,
            "uploads",
            "videos");

        Directory.CreateDirectory(folder);

        var name = Guid.NewGuid().ToString("N") + ".mp4";
        var fullPath = Path.Combine(folder, name);

        await using var output = File.Create(fullPath);
        await input.CopyToAsync(output);

        return "/uploads/videos/" + name;
    }
}