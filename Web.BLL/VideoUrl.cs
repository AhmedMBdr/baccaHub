namespace Web.BLL;

public static class VideoUrl
{
    public static string? ToEmbedUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        var host = uri.Host.ToLowerInvariant();
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uri.Query);

        var isYoutube = host is "youtu.be" or "www.youtu.be" or "youtube.com" or "www.youtube.com" or "youtube-nocookie.com" or "www.youtube-nocookie.com";
        var isDrive = host is "drive.google.com" or "www.drive.google.com";

        string? videoId = null;

        if (isYoutube)
        {
            if (host is "youtu.be" or "www.youtu.be")
            {
                videoId = segments.FirstOrDefault();
            }
            else if (segments.Length == 2 && segments[0] is "embed" or "shorts")
            {
                videoId = segments[1];
            }
            else if (segments.Length == 1 && segments[0] == "watch" && query.TryGetValue("v", out var id))
            {
                videoId = id.ToString();
            }
        }
        else if (isDrive)
        {
            if (segments.Length == 4 && segments[0] == "file" && segments[1] == "d" && segments[3] is "view" or "preview")
            {
                videoId = segments[2];
            }
            else if (segments.Length == 1 && segments[0] == "open" && query.TryGetValue("id", out var id))
            {
                videoId = id.ToString();
            }
        }

        if (videoId is null)
        {
            return null;
        }

        return isYoutube
            ? (videoId.Length == 11 && videoId.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-')
                ? $"https://www.youtube-nocookie.com/embed/{videoId}"
                : null)
            : (videoId.Length > 0 && videoId.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-')
                ? $"https://drive.google.com/file/d/{videoId}/preview"
                : null);
    }
}
