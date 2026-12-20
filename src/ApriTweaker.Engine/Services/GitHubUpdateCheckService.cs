using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Engine.Services;

public sealed class GitHubUpdateCheckService : IUpdateCheckService, IDisposable
{
    public const string DefaultLatestReleaseApiUrl = "https://api.github.com/repos/Aprilarius/apritweak/releases/latest";

    private readonly HttpClient _httpClient;
    private readonly string _apiUrl;
    private bool _disposed;

    public GitHubUpdateCheckService(HttpMessageHandler? handler = null, string? apiUrl = null)
    {
        _apiUrl = string.IsNullOrWhiteSpace(apiUrl) ? DefaultLatestReleaseApiUrl : apiUrl;
        _httpClient = handler is null
            ? new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }, disposeHandler: true)
            : new HttpClient(handler, disposeHandler: false);
        _httpClient.Timeout = TimeSpan.FromSeconds(12);
        _httpClient.MaxResponseContentBufferSize = 2 * 1024 * 1024;
        var assemblyVersion = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3)
            ?? typeof(GitHubUpdateCheckService).Assembly.GetName().Version?.ToString(3)
            ?? "6.2.2";
        _httpClient.DefaultRequestHeaders.UserAgent.Clear();
        _httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ApriTweaker", assemblyVersion));
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
    }

    public async Task<AppReleaseInfo> CheckLatestReleaseAsync(string currentVersion, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (AppBuildInfo.IsStoreBuild)
        {
            return new AppReleaseInfo(
                LatestVersion: NormalizeVersionString(currentVersion),
                IsUpdateAvailable: false,
                ReleaseUrl: string.Empty,
                ReleaseNotes: "Updates are managed automatically by Microsoft Store.",
                PublishedAt: null);
        }

        using var response = await _httpClient.GetAsync(_apiUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new AppReleaseInfo(
                LatestVersion: NormalizeVersionString(currentVersion),
                IsUpdateAvailable: false,
                ReleaseUrl: string.Empty,
                ReleaseNotes: string.Empty,
                PublishedAt: null);
        }

        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);

        var root = doc.RootElement;
        var rawTag = root.TryGetProperty("tag_name", out var tagProp) ? tagProp.GetString() ?? string.Empty : string.Empty;
        var rawHtmlUrl = root.TryGetProperty("html_url", out var urlProp) ? urlProp.GetString() ?? string.Empty : string.Empty;
        var safeHtmlUrl = SecurityGuard.IsAllowedReleaseUrl(rawHtmlUrl) ? rawHtmlUrl : string.Empty;
        var body = root.TryGetProperty("body", out var bodyProp) ? bodyProp.GetString() ?? string.Empty : string.Empty;
        DateTimeOffset? publishedAt = null;
        if (root.TryGetProperty("published_at", out var pubProp)
            && pubProp.ValueKind == JsonValueKind.String
            && DateTimeOffset.TryParse(pubProp.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsedDate))
        {
            publishedAt = parsedDate;
        }

        var normalizedLatest = NormalizeVersionString(rawTag);
        var normalizedCurrent = NormalizeVersionString(currentVersion);
        var isNewer = IsNewerVersion(rawTag, currentVersion);

        return new AppReleaseInfo(
            LatestVersion: string.IsNullOrWhiteSpace(normalizedLatest) ? normalizedCurrent : normalizedLatest,
            IsUpdateAvailable: isNewer,
            ReleaseUrl: safeHtmlUrl,
            ReleaseNotes: body.Trim(),
            PublishedAt: publishedAt);
    }

    public static string NormalizeVersionString(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "0.0.0";
        var s = raw.Trim();
        if (s.StartsWith('v') || s.StartsWith('V'))
        {
            s = s[1..];
        }
        var plusIdx = s.IndexOf('+');
        if (plusIdx >= 0) s = s[..plusIdx];
        var dashIdx = s.IndexOf('-');
        if (dashIdx >= 0) s = s[..dashIdx];
        return s.Trim();
    }

    public static bool IsNewerVersion(string latestRaw, string currentRaw)
    {
        if (!TryParseSemVer(latestRaw, out var latestVer, out var latestPre)
            || !TryParseSemVer(currentRaw, out var currentVer, out var currentPre))
        {
            return false;
        }

        var cmp = latestVer.CompareTo(currentVer);
        if (cmp != 0) return cmp > 0;

        // Stable release (empty prerelease) > prerelease for identical numeric tuple
        if (string.IsNullOrEmpty(latestPre) && !string.IsNullOrEmpty(currentPre)) return true;
        if (!string.IsNullOrEmpty(latestPre) && string.IsNullOrEmpty(currentPre)) return false;
        return ComparePrerelease(latestPre, currentPre) > 0;
    }

    private static int ComparePrerelease(string left, string right)
    {
        if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase)) return 0;
        var leftParts = left.Split('.', StringSplitOptions.RemoveEmptyEntries);
        var rightParts = right.Split('.', StringSplitOptions.RemoveEmptyEntries);
        var minLen = Math.Min(leftParts.Length, rightParts.Length);
        for (var i = 0; i < minLen; i++)
        {
            var lIsNum = int.TryParse(leftParts[i], NumberStyles.None, CultureInfo.InvariantCulture, out var lNum);
            var rIsNum = int.TryParse(rightParts[i], NumberStyles.None, CultureInfo.InvariantCulture, out var rNum);
            if (lIsNum && rIsNum)
            {
                var numCmp = lNum.CompareTo(rNum);
                if (numCmp != 0) return numCmp;
            }
            else if (lIsNum != rIsNum)
            {
                // SemVer 2.0.0: numeric identifiers always have lower precedence than non-numeric.
                return lIsNum ? -1 : 1;
            }
            else
            {
                var strCmp = string.Compare(leftParts[i], rightParts[i], StringComparison.OrdinalIgnoreCase);
                if (strCmp != 0) return strCmp;
            }
        }
        return leftParts.Length.CompareTo(rightParts.Length);
    }

    private static bool TryParseSemVer(string raw, out Version parsed, out string prerelease)
    {
        prerelease = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            parsed = new Version(0, 0, 0, 0);
            return false;
        }

        var s = raw.Trim();
        if (s.StartsWith('v') || s.StartsWith('V')) s = s[1..];
        var plusIdx = s.IndexOf('+');
        if (plusIdx >= 0) s = s[..plusIdx];
        var dashIdx = s.IndexOf('-');
        if (dashIdx >= 0)
        {
            prerelease = s[(dashIdx + 1)..].Trim();
            s = s[..dashIdx];
        }

        var trimmed = s.Trim();
        if (int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var singleMajor))
        {
            parsed = new Version(singleMajor, 0, 0, 0);
            return true;
        }

        if (!Version.TryParse(trimmed, out var v))
        {
            parsed = new Version(0, 0, 0, 0);
            return false;
        }

        parsed = new Version(
            v.Major,
            v.Minor < 0 ? 0 : v.Minor,
            v.Build < 0 ? 0 : v.Build,
            v.Revision < 0 ? 0 : v.Revision);
        return true;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _httpClient.Dispose();
    }
}
