using Microsoft.AspNetCore.WebUtilities;

namespace Web.BLL;

public static class ImageUrl
{
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.StartsWith("//", StringComparison.Ordinal))
        {
            return null;
        }

        if (trimmed.StartsWith('/'))
        {
            return trimmed.Contains('\\') ? null : trimmed;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            return null;
        }

        var host = uri.Host.ToLowerInvariant();
        if (host is "drive.google.com" or "www.drive.google.com")
        {
            var fileId = ExtractGoogleDriveFileId(uri);
            if (!string.IsNullOrEmpty(fileId))
            {
                return $"https://drive.google.com/thumbnail?id={fileId}&sz=w1000";
            }
        }

        return trimmed;
    }

    private static string? ExtractGoogleDriveFileId(Uri uri)
    {
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var query = QueryHelpers.ParseQuery(uri.Query);

        string? fileId = null;
        if (segments.Length >= 3 && segments[0] == "file" && segments[1] == "d")
        {
            fileId = segments[2];
        }
        else if (segments.Length == 1 && segments[0] is "open" or "uc" or "thumbnail" && query.TryGetValue("id", out var id))
        {
            fileId = id.ToString();
        }

        if (!string.IsNullOrEmpty(fileId) && fileId.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
        {
            return fileId;
        }

        return null;
    }
}
