using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Engine.Services;

/// <summary>
/// Standalone-only self-updater with strict GitHub URL allow-list and mandatory SHA-256 verification.
/// Completely disabled in Microsoft Store Edition (StoreBuild=true).
/// </summary>
public sealed class SelfUpdateService : ISelfUpdateService, IDisposable
{
    private readonly HttpClient _http;
    private readonly bool _ownsClient;
    private bool _disposed;

    public SelfUpdateService(HttpMessageHandler? handler = null)
    {
        if (handler is null)
        {
            _http = new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }, disposeHandler: true);
            _ownsClient = true;
        }
        else
        {
            _http = new HttpClient(handler, disposeHandler: false);
            _ownsClient = false;
        }
        _http.Timeout = TimeSpan.FromMinutes(3);
    }

    public static string? ParseSha256Sums(string? sumsContent, string fileName)
    {
        if (string.IsNullOrWhiteSpace(sumsContent) || string.IsNullOrWhiteSpace(fileName))
            return null;

        foreach (var rawLine in sumsContent.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.Length < 66) continue;
            var parts = line.Split([' ', '\t', '*'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;
            var hash = parts[0].Trim();
            var name = parts[^1].Trim();
            if (hash.Length == 64 && string.Equals(name, fileName, StringComparison.OrdinalIgnoreCase))
            {
                return hash.ToUpperInvariant();
            }
        }
        return null;
    }

    public static bool VerifySha256Bytes(ReadOnlySpan<byte> payload, string expectedSha256)
    {
        if (string.IsNullOrWhiteSpace(expectedSha256) || expectedSha256.Trim().Length != 64)
            return false;

        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(payload, hash);
        var actualHex = Convert.ToHexString(hash);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(actualHex),
            Encoding.ASCII.GetBytes(expectedSha256.Trim().ToUpperInvariant()));
    }

    public async Task<(bool Success, string Message)> DownloadVerifyAndApplyAsync(
        string downloadUrl,
        string expectedSha256,
        CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (AppBuildInfo.IsStoreBuild)
            return (false, "Автообновление отключено в Microsoft Store Edition (обновляется через Store).");

        if (!SecurityGuard.IsAllowedReleaseUrl(downloadUrl))
            return (false, "Заблокировано: URL обновления не принадлежит официальному репозиторию ApriTweaker.");

        if (string.IsNullOrWhiteSpace(expectedSha256) || expectedSha256.Trim().Length != 64)
            return (false, "Требуется корректная контрольная сумма SHA-256 (64 hex-символа).");

        var currentExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(currentExe) || !File.Exists(currentExe))
            return (false, "Не удалось определить путь текущего исполняемого файла.");

        var stageDir = Path.Combine(Path.GetTempPath(), $"ApriTweakerUpdate_{Guid.NewGuid():N}");
        Directory.CreateDirectory(stageDir);
        var stagedExe = Path.Combine(stageDir, "ApriTweaker.new.exe");

        try
        {
            using var resp = await _http.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
            var bytes = await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);

            if (!VerifySha256Bytes(bytes, expectedSha256))
            {
                return (false, "Ошибка безопасности: контрольная сумма SHA-256 скачанного файла не совпадает!");
            }

            await File.WriteAllBytesAsync(stagedExe, bytes, ct).ConfigureAwait(false);

            var pid = Environment.ProcessId;
            var safeCurrent = PowerShellHelper.EscapeSingleQuoted(currentExe);
            var safeStaged = PowerShellHelper.EscapeSingleQuoted(stagedExe);
            var safeStageDir = PowerShellHelper.EscapeSingleQuoted(stageDir);

            var swapScript = $$"""
                $ErrorActionPreference = 'SilentlyContinue'
                Wait-Process -Id {{pid}} -Timeout 15
                $copied = $false
                for ($i = 0; $i -lt 5; $i++) {
                    Start-Sleep -Milliseconds 400
                    Copy-Item -LiteralPath '{{safeStaged}}' -Destination '{{safeCurrent}}' -Force -ErrorAction SilentlyContinue
                    if ($?) { $copied = $true; break }
                }
                if ($copied) { Start-Process -FilePath '{{safeCurrent}}' }
                Remove-Item -LiteralPath '{{safeStageDir}}' -Recurse -Force
                """;

            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(swapScript));
            using var _ = Process.Start(new ProcessStartInfo("powershell.exe")
            {
                Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand {encoded}",
                UseShellExecute = false,
                CreateNoWindow = true
            });

            return (true, "Обновление проверено (SHA-256 OK). Перезапуск для применения...");
        }
        catch (OperationCanceledException)
        {
            try { if (Directory.Exists(stageDir)) Directory.Delete(stageDir, recursive: true); } catch { }
            throw;
        }
        catch (Exception ex)
        {
            try { if (Directory.Exists(stageDir)) Directory.Delete(stageDir, recursive: true); } catch { }
            return (false, $"Ошибка обновления: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_ownsClient) _http.Dispose();
    }
}
