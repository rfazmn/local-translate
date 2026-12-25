using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Models;

internal sealed class FileDownloader(HttpClient http, ILogger logger)
{
    public const string PartialSuffix = ".part";
    private const int MaxAttempts = 4;

    public TimeSpan StallTimeout { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(2);

    public async Task DownloadAsync(Uri url, string name, long expected, string path, ProgressMeter meter, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var partial = path + PartialSuffix;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await DownloadOnceAsync(url, name, expected, partial, meter, cancellationToken).ConfigureAwait(false);
                break;
            }
            catch (Exception e) when (attempt < MaxAttempts && !cancellationToken.IsCancellationRequested && IsTransient(e))
            {
                logger.LogWarning("Download of {File} was interrupted (attempt {Attempt}): {Reason}", name, attempt, e.Message);
                await Task.Delay(RetryDelay * attempt, cancellationToken).ConfigureAwait(false);
            }
        }

        File.Move(partial, path, overwrite: true);
    }

    public static long GetDownloadedSize(string path)
    {
        if (File.Exists(path))
        {
            return new FileInfo(path).Length;
        }

        return File.Exists(path + PartialSuffix) ? new FileInfo(path + PartialSuffix).Length : 0;
    }

    public static string GetLocalPath(string folder, string file)
    {
        var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(root, file));
        return path.StartsWith(root, StringComparison.OrdinalIgnoreCase)
            ? path
            : throw new ModelIntegrityException("A file path points outside the model folder.");
    }

    public static async Task VerifyAsync(string path, string name, string sha256, CancellationToken cancellationToken)
    {
        if (await HashAsync(path, cancellationToken).ConfigureAwait(false) != sha256)
        {
            Reject(path, name);
        }
    }

    public static void Reject(string path, string name)
    {
        File.Delete(path);
        throw new ModelIntegrityException(Texts.Get("{0} does not match its checksum and was deleted. Try the download again.", name));
    }

    public static async Task<string> HashAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, useAsync: true);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false));
    }

    private async Task DownloadOnceAsync(Uri url, string name, long expected, string partial, ProgressMeter meter, CancellationToken cancellationToken)
    {
        var existing = File.Exists(partial) ? new FileInfo(partial).Length : 0;
        if (existing > expected)
        {
            File.Delete(partial);
            meter.Add(-existing);
            existing = 0;
        }

        if (existing == expected && existing > 0)
        {
            return;
        }

        using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stall.CancelAfter(StallTimeout);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (existing > 0)
            {
                request.Headers.Range = new RangeHeaderValue(existing, null);
            }

            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stall.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            if (existing > 0 && response.StatusCode != HttpStatusCode.PartialContent)
            {
                meter.Add(-existing);
                existing = 0;
            }

            await using var source = await response.Content.ReadAsStreamAsync(stall.Token).ConfigureAwait(false);
            await using var target = new FileStream(partial, existing > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true);

            var buffer = new byte[1 << 17];
            var size = existing;
            while (true)
            {
                stall.CancelAfter(StallTimeout);
                var read = await source.ReadAsync(buffer, stall.Token).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                size += read;
                if (size > expected)
                {
                    throw new ModelIntegrityException(Texts.Get("{0} is larger than announced.", name));
                }

                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                meter.Add(read);
            }

            if (size < expected)
            {
                throw new IOException(Texts.Get("The connection closed after {0:N0} of {1:N0} bytes.", size, expected));
            }
        }
        catch (OperationCanceledException e) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(Texts.Get("The server stopped sending data."), e);
        }
        catch (ModelIntegrityException)
        {
            File.Delete(partial);
            throw;
        }
    }

    private static bool IsTransient(Exception e) => e switch
    {
        ModelIntegrityException => false,
        HttpRequestException { StatusCode: { } status } => (int)status >= 500 || status is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout,
        HttpRequestException or IOException or TimeoutException => true,
        _ => false,
    };
}
