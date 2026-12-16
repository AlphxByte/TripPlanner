using System.Text.RegularExpressions;

namespace TripPlanner.Services;

public static class MediaLinkParser
{
    // Returnează URL-ul de embed sau null dacă linkul nu e suportat
    public static string? ToEmbedUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        url = url.Trim();

        // YouTube: watch?v=ID, youtu.be/ID, shorts/ID, embed/ID
        var youtubeMatch = Regex.Match(url,
            @"(?:youtube\.com/(?:watch\?v=|shorts/|embed/)|youtu\.be/)([\w-]{11})");
        if (youtubeMatch.Success)
            return $"https://www.youtube.com/embed/{youtubeMatch.Groups[1].Value}";

        // Vimeo: vimeo.com/ID
        var vimeoMatch = Regex.Match(url, @"vimeo\.com/(\d+)");
        if (vimeoMatch.Success)
            return $"https://player.vimeo.com/video/{vimeoMatch.Groups[1].Value}";

        return null;
    }
}