namespace TripPlanner.Services;

public class FileUploadResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string? Url { get; init; }          // ex: "/uploads/images/abc123.jpg"
    public string? OriginalName { get; init; } // ex: "mountain.jpg"
}

public interface IFileService
{
    Task<FileUploadResult> SaveImageAsync(IFormFile file);
    Task<FileUploadResult> SaveVideoAsync(IFormFile file);
    void DeleteFile(string relativeUrl);
}