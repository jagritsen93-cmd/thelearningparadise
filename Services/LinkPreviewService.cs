using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace TheLearningParadise.Services;

public record LinkPreview(string Url, string Kind, string Title, string? ThumbnailUrl, string Source);

public interface ILinkPreviewService
{
    Task<LinkPreview> BuildAsync(Uri uri, string? typeLabel, string? fallbackTitle, CancellationToken ct = default);
}

/// <summary>Small pure helpers shared by the controller and the views (no network access).</summary>
public static class LinkHelpers
{
    /// <summary>Returns the 11-character video id for the common YouTube URL shapes, otherwise null.</summary>
    public static string? YouTubeId(Uri uri)
    {
        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.")) host = host.Substring(4);
        string? id = null;
        if (host == "youtu.be")
        {
            id = uri.AbsolutePath.Trim('/').Split('/')[0];
        }
        else if (host == "youtube.com" || host == "m.youtube.com" || host == "music.youtube.com" || host == "youtube-nocookie.com")
        {
            var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
            id = query["v"];
            if (string.IsNullOrEmpty(id))
            {
                var parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && (parts[0] == "embed" || parts[0] == "shorts" || parts[0] == "live" || parts[0] == "v")) id = parts[1];
            }
        }
        return id != null && Regex.IsMatch(id, "^[A-Za-z0-9_-]{11}$") ? id : null;
    }

    public static string YouTubeThumbnail(string videoId) => "https://i.ytimg.com/vi/" + videoId + "/hqdefault.jpg";

    /// <summary>
    /// Older posts stored the resource as a text line at the end of the message
    /// ("Shared free resource (Type): https://..."). This splits that line back out.
    /// </summary>
    public static (string Body, string? Url, string? Type) SplitLegacyResource(string? body)
    {
        const string marker = "Shared free resource (";
        var lines = (body ?? string.Empty).Replace("\r\n", "\n").Split('\n');
        string? url = null;
        string? type = null;
        var kept = new List<string>();
        foreach (var line in lines)
        {
            var trimmed = line.TrimStart();
            if (url == null && trimmed.StartsWith(marker, StringComparison.Ordinal))
            {
                var close = trimmed.IndexOf("):", StringComparison.Ordinal);
                if (close > 0)
                {
                    var candidate = trimmed.Substring(close + 2).Trim();
                    if (Uri.TryCreate(candidate, UriKind.Absolute, out var parsed) &&
                        (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps))
                    {
                        type = trimmed.Substring(marker.Length, close - marker.Length);
                        url = parsed.AbsoluteUri;
                        continue;
                    }
                }
            }
            kept.Add(line);
        }
        return (string.Join("\n", kept).Trim(), url, type);
    }
}

public class LinkPreviewService : ILinkPreviewService
{
    // One shared client. Its connect step only allows PUBLIC internet addresses, so a posted link can never make
    // the server call localhost, a private network or a cloud metadata address (this also covers redirects).
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 3,
            ConnectTimeout = TimeSpan.FromSeconds(4),
            ConnectCallback = async (context, cancellationToken) =>
            {
                var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken);
                var allowed = addresses.Where(IsPublicAddress).ToArray();
                if (allowed.Length == 0) throw new HttpRequestException("That address is not allowed.");
                var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(allowed, context.DnsEndPoint.Port, cancellationToken);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            }
        };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(6) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; TheLearningParadiseBot/1.0)");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml");
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
        return client;
    }

    internal static bool IsPublicAddress(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || ip.Equals(IPAddress.None)) return false;
        var b = ip.GetAddressBytes();
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            if (b[0] == 0 || b[0] == 10 || b[0] == 127) return false;
            if (b[0] == 169 && b[1] == 254) return false;                  // link-local / cloud metadata
            if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return false;
            if (b[0] == 192 && b[1] == 168) return false;
            if (b[0] == 100 && b[1] >= 64 && b[1] <= 127) return false;    // carrier-grade NAT
            if (b[0] >= 224) return false;                                  // multicast / reserved
            return true;
        }
        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast) return false;
            if ((b[0] & 0xFE) == 0xFC) return false;                        // unique local fc00::/7
            return true;
        }
        return false;
    }

    public async Task<LinkPreview> BuildAsync(Uri uri, string? typeLabel, string? fallbackTitle, CancellationToken ct = default)
    {
        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.")) host = host.Substring(4);
        var fallback = Tidy(fallbackTitle, 200);

        // ---- YouTube: thumbnail is predictable, the title comes from YouTube's public oEmbed endpoint.
        var videoId = LinkHelpers.YouTubeId(uri);
        var isYouTubeHost = host == "youtube.com" || host == "m.youtube.com" || host == "music.youtube.com" || host == "youtu.be";
        if (videoId != null)
        {
            var info = await TryYouTubeOEmbedAsync("https://www.youtube.com/watch?v=" + videoId, ct);
            return new LinkPreview(uri.AbsoluteUri, "YouTube video", Tidy(info.Title, 200) ?? fallback ?? "YouTube video",
                LinkHelpers.YouTubeThumbnail(videoId), info.Author != null ? "YouTube · " + Tidy(info.Author, 150) : "YouTube");
        }
        if (isYouTubeHost && uri.Query.Contains("list=", StringComparison.OrdinalIgnoreCase))
        {
            var info = await TryYouTubeOEmbedAsync(uri.AbsoluteUri, ct);
            return new LinkPreview(uri.AbsoluteUri, "YouTube playlist", Tidy(info.Title, 200) ?? fallback ?? "YouTube playlist",
                Safe(info.Thumb), info.Author != null ? "YouTube · " + Tidy(info.Author, 150) : "YouTube");
        }

        var path = uri.AbsolutePath;
        var fileName = Tidy(Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1)), 120);

        // ---- Direct image / PDF links
        if (Regex.IsMatch(path, @"\.(png|jpe?g|gif|webp)$", RegexOptions.IgnoreCase))
            return new LinkPreview(uri.AbsoluteUri, "Image", fallback ?? fileName ?? "Image", Safe(uri.AbsoluteUri), host);
        if (path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return new LinkPreview(uri.AbsoluteUri, "PDF", fallback ?? fileName ?? "PDF document", null, host);

        // ---- Any other page: read its Open Graph / <title> metadata (best effort).
        string? title = null, image = null, site = null;
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(6));
            var html = await ReadHtmlAsync(uri, cts.Token);
            if (html != null)
            {
                title = MetaContent(html, "og:title", "twitter:title");
                if (string.IsNullOrWhiteSpace(title))
                {
                    var t = Regex.Match(html, @"<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                    if (t.Success) title = WebUtility.HtmlDecode(t.Groups[1].Value);
                }
                site = MetaContent(html, "og:site_name");
                var rawImage = MetaContent(html, "og:image", "og:image:url", "twitter:image", "twitter:image:src");
                if (!string.IsNullOrWhiteSpace(rawImage) && Uri.TryCreate(uri, rawImage, out var absolute) &&
                    (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
                    image = absolute.AbsoluteUri;
            }
        }
        catch
        {
            // Offline, blocked or slow site: fall back to the plain card below.
        }

        var kind = Tidy(typeLabel, 40) ?? "Website";
        return new LinkPreview(uri.AbsoluteUri, kind, Tidy(title, 200) ?? fallback ?? host, Safe(image), Tidy(site, 150) ?? host);
    }

    private static async Task<(string? Title, string? Author, string? Thumb)> TryYouTubeOEmbedAsync(string url, CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(4));
            using var response = await Http.GetAsync("https://www.youtube.com/oembed?format=json&url=" + Uri.EscapeDataString(url), cts.Token);
            if (!response.IsSuccessStatusCode) return (null, null, null);
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cts.Token));
            string? Get(string name) =>
                doc.RootElement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            return (Get("title"), Get("author_name"), Get("thumbnail_url"));
        }
        catch
        {
            return (null, null, null);
        }
    }

    private static async Task<string?> ReadHtmlAsync(Uri uri, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) return null;
        var mediaType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
        if (!mediaType.Contains("html", StringComparison.OrdinalIgnoreCase)) return null;
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var buffer = new byte[200_000]; // metadata is in the first part of the page
        var total = 0;
        while (total < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), ct);
            if (read == 0) break;
            total += read;
        }
        return Encoding.UTF8.GetString(buffer, 0, total);
    }

    private static string? MetaContent(string html, params string[] keys)
    {
        foreach (Match match in Regex.Matches(html, @"<meta\b[^>]*>", RegexOptions.IgnoreCase))
        {
            var tag = match.Value;
            var key = Attr(tag, "property") ?? Attr(tag, "name");
            if (key == null) continue;
            foreach (var wanted in keys)
            {
                if (!string.Equals(key, wanted, StringComparison.OrdinalIgnoreCase)) continue;
                var content = Attr(tag, "content");
                if (!string.IsNullOrWhiteSpace(content)) return WebUtility.HtmlDecode(content).Trim();
            }
        }
        return null;
    }

    private static string? Attr(string tag, string name)
    {
        var m = Regex.Match(tag, @"\b" + name + @"\s*=\s*(?:""([^""]*)""|'([^']*)')", RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        return m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
    }

    private static string? Safe(string? url) =>
        !string.IsNullOrWhiteSpace(url) && url.Length <= 500 && url.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? url : null;

    private static string? Tidy(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var cleaned = Regex.Replace(value, @"\s+", " ").Trim();
        return cleaned.Length <= max ? cleaned : cleaned.Substring(0, max - 1).TrimEnd() + "…";
    }
}
