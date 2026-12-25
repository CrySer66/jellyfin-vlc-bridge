using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace JellyfinVlcBridge.Core;

public sealed class PlaybackException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;

    // These identifiers cross the native messaging boundary. Never send paths,
    // server responses or exception text to a Jellyfin tab.
    public static string Classify(Exception error) => error switch
    {
        PlaybackException known => known.Code,
        HttpRequestException { StatusCode: HttpStatusCode.Unauthorized } => "authentication_required",
        HttpRequestException { StatusCode: HttpStatusCode.Forbidden } => "access_denied",
        HttpRequestException { StatusCode: HttpStatusCode.NotFound } => "item_not_found",
        HttpListenerException or System.Net.Sockets.SocketException => "relay_failed",
        OperationCanceledException or TimeoutException => "server_timeout",
        HttpRequestException { StatusCode: null } => "server_unreachable",
        HttpRequestException or JsonException => "server_response",
        System.ComponentModel.Win32Exception => "vlc_launch",
        ArgumentException => "invalid_request",
        _ => "request_failed"
    };
}

public sealed record PlaybackCheck(bool Passed, string Code, long DecodedFrames = 0)
{
    public static async Task<PlaybackCheck> RunAsync(bool headless = false)
    {
        try
        {
            var (config, token) = Connection();
            return await VerifyAsync(config, token, headless);
        }
        catch (Exception error)
        {
            return new(false, PlaybackException.Classify(error));
        }
    }

    internal static async Task<PlaybackCheck> VerifyAsync(BridgeConfig config, string token, bool headless)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
            var client = new JellyfinClient(http, config.ServerUrl, token, config.DeviceId);
            // Authenticate against the configured server without opening a title or a playback session.
            try
            {
                var user = await client.GetCurrentUserAsync();
                if (string.IsNullOrWhiteSpace(user.Id)) return new(false, "server_response");
            }
            catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.NotFound)
            {
                return new(false, "server_response");
            }
            return await DecodeAsync(Player(config), headless);
        }
        catch (Exception error)
        {
            return new(false, PlaybackException.Classify(error));
        }
    }

    public static (BridgeConfig Config, string Token) Connection()
    {
        BridgeConfig config;
        try { config = BridgeConfig.Load(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or ArgumentException)
        {
            throw new PlaybackException("configuration_required", UiLanguage.Text(
                "Check the Bridge settings.", "Vérifiez la configuration du Bridge.",
                "Comprueba la configuración del Bridge."));
        }
        var token = new EnvironmentOrWindowsCredentialStore().Read(SecretKeys.ForServer(config.ServerUrl));
        if (string.IsNullOrWhiteSpace(token))
            throw new PlaybackException("authentication_required", UiLanguage.Text(
                "Connect Jellyfin using Quick Connect.", "Connectez Jellyfin avec Quick Connect.",
                "Conecta Jellyfin mediante Quick Connect."));
        return (config, token);
    }

    public static string Player(BridgeConfig config)
    {
        var path = VlcLauncher.Resolve(config.VlcPath);
        if (OperatingSystem.IsWindows() && !File.Exists(path))
            throw new PlaybackException("vlc_missing", UiLanguage.Text(
                "Check the VLC path.", "Vérifiez le chemin de VLC.",
                "Comprueba la ruta de VLC."));
        return path;
    }

    internal static async Task<PlaybackCheck> DecodeAsync(string executable, bool headless)
    {
        // There is no network transport behind this client. Only the local VLC
        // process connects to the same loopback relay used by ordinary media.
        using var sample = new HttpClient(new SampleHandler());
        await using var proxy = new AuthenticatedStreamProxy(sample, "http://sample.invalid/video.mp4", "local-test");
        string url;
        try { url = proxy.Start(); }
        catch (Exception e) when (e is HttpListenerException or System.Net.Sockets.SocketException)
        {
            return new(false, "relay_failed");
        }

        var options = VlcControlOptions.Create();
        using var process = VlcLauncher.StartSample(executable, url, options, headless);
        using var controller = new VlcController(options);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(16));
        var contacted = false;
        long decoded = 0;
        // VLC 3 may report time=0 throughout a short, fully buffered MP4.
        // Confirm that the decoder advances on separate active samples.
        long? firstDecoded = null;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var advanced = false;
        try
        {
            while (!process.HasExited)
            {
                try
                {
                    var status = await controller.GetStatusAsync(timeout.Token);
                    contacted = true;
                    decoded = Math.Max(decoded, status.Statistics?.DecodedVideo ?? 0);
                    if (status.IsActive && decoded > 0)
                    {
                        firstDecoded ??= decoded;
                        advanced |= decoded > firstDecoded.Value || status.Time >= 1;
                    }
                }
                catch (Exception error) when (error is HttpRequestException or JsonException or TaskCanceledException)
                {
                    // VLC's HTTP endpoint appears after process creation and closes before exit.
                }
                await Task.Delay(200, timeout.Token);
            }
            if (advanced && stopwatch.Elapsed >= TimeSpan.FromSeconds(4) && process.ExitCode == 0) return new(true, "ok", decoded);
            return new(false, contacted ? "decode_failed" : "vlc_control", decoded);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            // Only stop this dedicated, --no-one-instance sample player.
            if (!process.HasExited)
            {
                try { process.Kill(); }
                catch (InvalidOperationException) { }
            }
            return new(false, contacted ? "decode_failed" : "vlc_control");
        }
    }

    internal sealed class SampleHandler : HttpMessageHandler
    {
        private readonly byte[] video = ReadSample();

        private static byte[] ReadSample()
        {
            using var data = typeof(PlaybackCheck).Assembly.GetManifestResourceStream("JellyfinVlcBridge.Core.PlaybackSample.mp4")
                ?? throw new InvalidDataException(UiLanguage.Text(
                    "The test video is missing.", "Vidéo de test absente.",
                    "Falta el vídeo de prueba."));
            var bytes = new byte[checked((int)data.Length)];
            data.ReadExactly(bytes);
            return bytes;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var range = request.Headers.Range?.Ranges.FirstOrDefault();
            var offset = range?.From ?? (range?.To is long suffix ? Math.Max(0, video.Length - suffix) : 0);
            var end = range?.From != null ? Math.Min(range.To ?? long.MaxValue, video.Length - 1) : video.Length - 1;
            if (offset > end)
            {
                var invalid = new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable);
                invalid.Content.Headers.ContentRange = new ContentRangeHeaderValue(video.Length);
                return Task.FromResult(invalid);
            }
            var result = new HttpResponseMessage(range is null ? HttpStatusCode.OK : HttpStatusCode.PartialContent)
            {
                Content = new ByteArrayContent(video, (int)offset, (int)(end - offset + 1))
            };
            result.Headers.AcceptRanges.Add("bytes");
            result.Content.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
            if (range != null) result.Content.Headers.ContentRange = new ContentRangeHeaderValue(offset, end, video.Length);
            return Task.FromResult(result);
        }
    }
}
