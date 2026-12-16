namespace TripPlanner.Models;

public class FileStorageOptions
{
    public string UploadFolder { get; set; } = "uploads";
    public int MaxFileSizeMB { get; set; } = 10;
    public string[] AllowedImageExtensions { get; set; } = [".jpg", ".jpeg", ".png", ".gif", ".webp"];
    public string[] AllowedVideoExtensions { get; set; } = [".mp4", ".webm"];

}