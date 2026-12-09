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
        var isVimeo = host is "vimeo.com" or "www.vimeo.com" or "player.vimeo.com";
        var isFacebook = host is "facebook.com" or "www.facebook.com" or "fb.watch" or "www.fb.watch";
        var isInstagram = host is "instagram.com" or "www.instagram.com";
        var isTikTok = host is "tiktok.com" or "www.tiktok.com" or "vm.tiktok.com" or "vt.tiktok.com";
        var isWistia = host is "wistia.com" or "www.wistia.com" or "fast.wistia.net" or "embed.wistia.com";
        var isStream = host is "stream.microsoft.com" or "web.microsoftstream.com";
        var isDropbox = host is "dropbox.com" or "www.dropbox.com";
        var isOneDrive = host is "onedrive.live.com" or "1drv.ms";

        string? videoId = null;
        string? embedUrl = null;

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

            if (videoId is not null && videoId.Length == 11 && videoId.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
            {
                embedUrl = $"https://www.youtube-nocookie.com/embed/{videoId}";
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

            if (videoId is not null && videoId.Length > 0 && videoId.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
            {
                embedUrl = $"https://drive.google.com/file/d/{videoId}/preview";
            }
        }
        else if (isVimeo)
        {
            if (host is "player.vimeo.com")
            {
                videoId = segments.FirstOrDefault();
            }
            else if (segments.Length >= 1 && long.TryParse(segments[0], out _))
            {
                videoId = segments[0];
            }
            else if (query.TryGetValue("video_id", out var id) || query.TryGetValue("h", out id))
            {
                videoId = id.ToString();
            }

            if (videoId is not null && long.TryParse(videoId, out _))
            {
                embedUrl = $"https://player.vimeo.com/video/{videoId}";
            }
        }
        else if (isFacebook)
        {
            if (host is "fb.watch" or "www.fb.watch")
            {
                videoId = segments.FirstOrDefault();
            }
            else if (segments.Length >= 3 && segments[0] is "watch" or "video" && query.TryGetValue("v", out var fbId))
            {
                videoId = fbId.ToString();
            }
            else if (query.TryGetValue("id", out var fbId2))
            {
                videoId = fbId2.ToString();
            }

            if (videoId is not null && videoId.Length > 0)
            {
                embedUrl = $"https://www.facebook.com/plugins/video.php?href=https://www.facebook.com/watch/?v={videoId}";
            }
        }
        else if (isInstagram)
        {
            if (segments.Length >= 3 && segments[0] is "p" or "reel" or "tv")
            {
                videoId = segments[1];
            }
            else if (query.TryGetValue("igshid", out var igId))
            {
                videoId = igId.ToString();
            }

            if (videoId is not null && videoId.Length > 0)
            {
                embedUrl = $"https://www.instagram.com/p/{videoId}/embed/";
            }
        }
        else if (isTikTok)
        {
            if (host is "vm.tiktok.com" or "vt.tiktok.com")
            {
                videoId = segments.FirstOrDefault();
            }
            else if (segments.Length >= 4 && segments[0] == "@" && segments[2] == "video")
            {
                videoId = segments[3];
            }
            else if (query.TryGetValue("item_id", out var id) || query.TryGetValue("video_id", out id))
            {
                videoId = id.ToString();
            }

            if (videoId is not null && videoId.Length > 0 && long.TryParse(videoId, out _))
            {
                embedUrl = $"https://www.tiktok.com/embed/v2/{videoId}";
            }
        }
        else if (isWistia)
        {
            if (host is "fast.wistia.net" or "embed.wistia.com")
            {
                videoId = segments.FirstOrDefault();
            }
            else if (segments.Length >= 2 && segments[0] == "medias")
            {
                videoId = segments[1];
            }
            else if (query.TryGetValue("wvideo", out var id))
            {
                videoId = id.ToString();
            }

            if (videoId is not null && videoId.Length > 0)
            {
                embedUrl = $"https://fast.wistia.net/embed/iframe/{videoId}";
            }
        }
        else if (isStream)
        {
            if (segments.Length >= 3 && segments[0] == "video")
            {
                videoId = segments[2];
            }
            else if (query.TryGetValue("id", out var id))
            {
                videoId = id.ToString();
            }

            if (videoId is not null && videoId.Length > 0)
            {
                embedUrl = $"https://web.microsoftstream.com/embed/video/{videoId}";
            }
        }
        else if (isDropbox)
        {
            if (segments.Length >= 2 && segments[0] == "s" && query.TryGetValue("dl", out var dl) && dl == "0")
            {
                videoId = segments[1];
            }
            else if (segments.Length >= 1 && query.TryGetValue("raw", out var raw) && raw == "1")
            {
                videoId = segments[0];
            }

            if (videoId is not null && videoId.Length > 0)
            {
                embedUrl = $"https://www.dropbox.com/s/{videoId}?raw=1";
            }
        }
        else if (isOneDrive)
        {
            if (segments.Length >= 2 && segments[0] == "embed")
            {
                videoId = segments[1];
            }
            else if (query.TryGetValue("cid", out var cid) && query.TryGetValue("resid", out var resid))
            {
                videoId = $"{cid}/{resid}";
            }

            if (videoId is not null && videoId.Length > 0)
            {
                embedUrl = $"https://onedrive.live.com/embed?cid={videoId.Split('/')[0]}&resid={videoId.Split('/')[1]}&authkey=";
            }
        }

        return embedUrl;
    }
}
