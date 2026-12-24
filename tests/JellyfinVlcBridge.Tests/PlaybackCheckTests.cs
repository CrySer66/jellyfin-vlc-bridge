using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using JellyfinVlcBridge.Core;

internal static class PlaybackCheckTests
{
    private static void Check(bool success, string name)
    {
        if (!success) throw new InvalidOperationException(name);
    }

    public static async Task SampleAsync()
    {
        using var sample = new HttpClient(new PlaybackCheck.SampleHandler());
        await using var proxy = new AuthenticatedStreamProxy(sample, "http://sample.invalid/video.mp4", "local-test");
        var url = proxy.Start();
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        using var head = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, url));
        var size = head.Content.Headers.ContentLength;
        Check(head.IsSuccessStatusCode && size > 10000 && head.Content.Headers.ContentType?.MediaType == "video/mp4", "video headers");
        Check((await head.Content.ReadAsByteArrayAsync()).Length == 0, "HEAD body");
        using var range = new HttpRequestMessage(HttpMethod.Get, url);
        range.Headers.Range = new RangeHeaderValue(4, 7);
        using var response = await client.SendAsync(range);
        Check(response.StatusCode == HttpStatusCode.PartialContent && await response.Content.ReadAsStringAsync() == "ftyp", "MP4 signature");
        Check(response.Content.Headers.ContentRange?.Length == size, "range size");
        using var invalid = new HttpRequestMessage(HttpMethod.Get, url);
        invalid.Headers.Range = new RangeHeaderValue(size, null);
        using var beyond = await client.SendAsync(invalid);
        Check(beyond.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable, "invalid range");
        var status = JsonSerializer.Deserialize<VlcStatus>("""{"state":"playing","time":0,"stats":{"decodedvideo":18}}""");
        Check(status is { IsActive: true, Statistics.DecodedVideo: 18 }, "VLC decode counters");
    }

    public static Task FailuresAsync()
    {
        foreach (var (error, code) in new (Exception, string)[]
        {
            (new HttpRequestException("private", null, HttpStatusCode.Unauthorized), "authentication_required"),
            (new HttpRequestException("private", null, HttpStatusCode.Forbidden), "access_denied"),
            (new HttpRequestException("private", null, HttpStatusCode.NotFound), "item_not_found"),
            (new HttpRequestException("private", null, HttpStatusCode.BadGateway), "server_response"),
            (new HttpRequestException("private"), "server_unreachable"),
            (new TaskCanceledException("private"), "server_timeout"),
            (new System.ComponentModel.Win32Exception(2), "vlc_launch"),
            (new PlaybackException("source_changed", "private"), "source_changed"),
            (new IOException("private"), "request_failed")
        }) Check(PlaybackException.Classify(error) == code, code);

        var path = Path.Combine(Path.GetTempPath(), "jvb-quick-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, """{"rememberChoices":true,"startMode":"restart","scopes":{"episode":"single"}}""");
            var old = PlaybackPreferencesStore.Load(path);
            Check(!old.QuickPlay && old.Scopes["episode"] == "single", "old preferences");
            Parallel.Invoke(
                () => PlaybackPreferencesStore.Update(p => p with { QuickPlay = true }, path),
                () => PlaybackPreferencesStore.Update(p => p.WithChoice(true, "restart", "season", "all"), path));
            Check(PlaybackPreferencesStore.Load(path).Scopes["season"] == "all", "concurrent updates");
            var loaded = PlaybackPreferencesStore.Load(path);
            Check(loaded.QuickPlay && loaded.StartMode == "restart", "save and restore");
            Check(loaded.WithChoice(true, "resume", "movie", "single").QuickPlay, "preserve opt-in");
        }
        finally { File.Delete(path); }
        return Task.CompletedTask;
    }

    public static async Task ResponsesAsync()
    {
        foreach (var modern in new[] { false, true })
        {
            using var http = new HttpClient(new FixtureHandler(modern));
            var api = new JellyfinClient(http, "https://example.invalid/jellyfin", "secret", modern ? "test-desktop" : null);
            var movie = await api.GetItemAsync("user", "film");
            Check(movie.UserData?.PlaybackPositionTicks == TimeSpan.FromMinutes(2).Ticks, "resume");
            Check(MediaSourceSelector.Select(movie, "uhd")?.Id == "uhd", "selected 4K source");
            Check(MediaSourceSelector.Label(movie.MediaSources![1], 1).Contains("4K"), "4K label");
            var series = await api.GetItemAsync("user", "series");
            var next = await PlaybackQueueResolver.ResolveAsync(api, "user", series);
            Check(next.Count == 1 && next[0].Id == "two", "next episode with or without NextUp");
            var all = await PlaybackQueueResolver.ResolveAsync(api, "user", series, PlaybackScope.All);
            Check(all.Count == 2 && all[0].Id == "one", "whole series");
        }
    }

    // Simulated shapes, not a live-server version test. Older responses can
    // have no NextUp and items with a path but no MediaSources array.
    private sealed class FixtureHandler(bool modern) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var auth = AuthorizationAssertions.Read(request);
            Check(auth.ContainsKey("DeviceId") == modern, "optional device id");
            Check(request.Method == HttpMethod.Get, "read-only");
            string payload = request.RequestUri!.AbsolutePath switch
            {
                "/jellyfin/Users/user/Items/film" => """{"Id":"film","Type":"Movie","UserData":{"PlaybackPositionTicks":1200000000},"MediaSources":[{"Id":"hd","Name":"1080p"},{"Id":"uhd","MediaStreams":[{"Type":"Video","Height":2160}]}]}""",
                "/jellyfin/Users/user/Items/series" => """{"Id":"series","Type":"Series"}""",
                "/jellyfin/Shows/series/Episodes" when modern => """{"Items":[{"Id":"one","MediaSources":[{"Id":"a"}]},{"Id":"two","MediaSources":[{"Id":"b"}]}]}""",
                "/jellyfin/Shows/series/Episodes" => """{"Items":[{"Id":"one","Path":"/one","UserData":{"Played":true}},{"Id":"two","Path":"/two","UserData":{"PlaybackPositionTicks":1200000000}}]}""",
                "/jellyfin/Shows/NextUp" => modern ? """{"Items":[{"Id":"two"}]}""" : """{"Items":[]}""",
                _ => throw new InvalidOperationException("Unexpected API endpoint")
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        }
    }
}
