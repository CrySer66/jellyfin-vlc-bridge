using System.Net;
using System.Net.Http.Json;
using JellyfinVlcBridge.Core;

internal static class BridgeDiagnosticsTests
{
    public static async Task RunAsync()
    {
        foreach (var (status, expectedCode, expectedConnected) in new[]
        {
            (HttpStatusCode.Unauthorized, "jellyfin.authentication-required", false),
            (HttpStatusCode.ServiceUnavailable, "jellyfin.unreachable", false),
            (HttpStatusCode.Forbidden, "jellyfin.unreachable", false),
            (HttpStatusCode.OK, "jellyfin.ready", true)
        })
        {
            using var http = new HttpClient(new DiagnosticHandler(status));
            var result = await BridgeDiagnostics.CheckJellyfinConnectionAsync(
                new JellyfinClient(http, "http://test.invalid", "fictional-token", "test-device"));
            if (result.Code != expectedCode || result.Connected != expectedConnected)
                throw new InvalidOperationException($"HTTP {(int)status}: unexpected diagnostic {result.Code}.");
            if (result.Message.Contains("fictional-token", StringComparison.Ordinal))
                throw new InvalidOperationException("A credential appeared in the diagnostic.");
        }
    }

    public static async Task VersionAsync()
    {
        foreach (var (json, expected) in new[] {
            ("{\"Version\":\"12.4.0\"}", "12.4.0"), ("{}", null), ("not JSON", null), ("{\"Version\":55}", null)
        })
        {
            using var http = new HttpClient(new VersionHandler(json));
            if (await BridgeDiagnostics.ReadVersionAsync(http, "http://test.invalid/prefix/", default) != expected)
                throw new InvalidOperationException("The optional server version was not handled correctly.");
        }
        foreach (var (raw, expected) in new[] { ("3,0,23,0", true), ("3,0,24,0", false), ("4.0", false), (null, false) })
            if (BridgeDiagnostics.OlderThan(raw, new Version(3,0,24)) != expected)
                throw new InvalidOperationException("Unexpected VLC upgrade recommendation.");
    }

    private sealed class VersionHandler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath != "/prefix/System/Info/Public" || request.Headers.Authorization != null)
                throw new InvalidOperationException("Unexpected version request.");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }

    private sealed class DiagnosticHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath != "/Users/Me")
                throw new InvalidOperationException("Unexpected diagnostic endpoint.");
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = JsonContent.Create(new { Id = "test-user", Name = "Test" })
            });
        }
    }
}
