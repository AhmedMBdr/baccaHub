namespace Web.BLL;

public static class YoutubeVideoUrl
{
    public static string? ToEmbedUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        var host = uri.Host.ToLowerInvariant();
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        string? videoId = null;

        if (host is "youtu.be" or "www.youtu.be")
        {
            videoId = segments.FirstOrDefault();
        }
        else if (host is "youtube.com" or "www.youtube.com" or "youtube-nocookie.com" or "www.youtube-nocookie.com")
        {
            if (segments.Length == 2 && segments[0] is "embed" or "shorts")
            {
                videoId = segments[1];
            }
            else if (segments.Length == 1 && segments[0] == "watch")
            {
                videoId = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uri.Query).TryGetValue("v", out var id)
                    ? id.ToString()
                    : null;
            }
        }

        return videoId is { Length: 11 } && videoId.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-')
            ? $"https://www.youtube-nocookie.com/embed/{videoId}"
            : null;
    }
}
