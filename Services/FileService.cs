using Microsoft.Extensions.Options;
using TripPlanner.Models;

namespace TripPlanner.Services;

public class FileService : IFileService
{
    private readonly IWebHostEnvironment _env;
    private readonly FileStorageOptions _options;

    public FileService(IWebHostEnvironment env, IOptions<FileStorageOptions> options)
    {
        _env = env;
        _options = options.Value;
    }

    public Task<FileUploadResult> SaveImageAsync(IFormFile file) =>
        SaveAsync(file, _options.AllowedImageExtensions, "images");

    public Task<FileUploadResult> SaveVideoAsync(IFormFile file) =>
        SaveAsync(file, _options.AllowedVideoExtensions, "videos");

    private async Task<FileUploadResult> SaveAsync(
        IFormFile file, string[] allowedExtensions, string subfolder)
    {
        // 1. Validări de bază
        if (file == null || file.Length == 0)
            return Fail("Fișierul este gol.");

        if (file.Length > _options.MaxFileSizeMB * 1024L * 1024L)
            return Fail($"Fișierul depășește limita de {_options.MaxFileSizeMB} MB.");

        // 2. Validare extensie (nu ne bazăm pe Content-Type, poate fi falsificat)
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
            return Fail($"Tip de fișier neacceptat ({extension}). Permise: {string.Join(", ", allowedExtensions)}.");

        // 3. Nume unic pe disc: Guid + extensia originală
        var uniqueName = $"{Guid.NewGuid():N}{extension}";

        // 4. Calea fizică: wwwroot/uploads/{subfolder}/
        var folderPath = Path.Combine(_env.WebRootPath, _options.UploadFolder, subfolder);
        Directory.CreateDirectory(folderPath);

        var filePath = Path.Combine(folderPath, uniqueName);

        // 5. Scriem fișierul pe disc
        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        // 6. URL-ul relativ e cel salvat în DB
        return new FileUploadResult
        {
            Success = true,
            Url = $"/{_options.UploadFolder}/{subfolder}/{uniqueName}",
            OriginalName = Path.GetFileName(file.FileName)
        };


    }

    public void DeleteFile(string relativeUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl)) return;

        // Securitate: acceptăm doar căi din folderul de uploads
        var prefix = $"/{_options.UploadFolder}/";
        if (!relativeUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return;

        var relativePath = relativeUrl[prefix.Length..];
        if (relativePath.Contains("..")) return; // blochează path traversal

        var fullPath = Path.Combine(_env.WebRootPath, _options.UploadFolder,
            relativePath.Replace('/', Path.DirectorySeparatorChar));

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    private static FileUploadResult Fail(string error) =>
        new() { Success = false, Error = error };
}