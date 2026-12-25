using System.Text.Json;
using Microsoft.Win32;

namespace JellyfinVlcBridge.Core;

public sealed record BridgeHealthFinding(
    string Component,
    string Code,
    string Severity,
    string Message,
    string Action);

public sealed record BridgeHealthStatus(
    string Version,
    string ConfigPath,
    bool Configured,
    string? ServerUrl,
    bool SecretReady,
    bool JellyfinConnected,
    string? JellyfinUser,
    string JellyfinMessage,
    bool VlcReady,
    string? VlcPath,
    string? VlcVersion,
    bool ProtocolReady,
    bool NativeMessagingReady,
    bool ExtensionActive,
    string? ExtensionVersion,
    DateTimeOffset? ExtensionLastSeenUtc,
    string PlaybackMode,
    string LogPath,
    bool Ready,
    IReadOnlyList<BridgeHealthFinding> Findings)
{
    public string? JellyfinVersion { get; init; }
    public bool JellyfinUpdateRecommended => BridgeDiagnostics.OlderThan(JellyfinVersion, new Version(12, 4, 0));
    public bool VlcUpdateRecommended => BridgeDiagnostics.OlderThan(VlcVersion, new Version(3, 0, 24));
    public bool ExtensionIdle => !ExtensionActive && ExtensionLastSeenUtc.HasValue && NativeMessagingReady && ProtocolReady;
}

public static class BridgeDiagnostics
{
    public static async Task<BridgeHealthStatus> CheckAsync(CancellationToken cancellationToken = default)
    {
        BridgeConfig? config = null;
        try { config = BridgeConfig.Load(); }
        catch (Exception exception)
        {
            return Empty(UiLanguage.Text(
                "Missing or invalid configuration: ",
                "Configuration absente ou invalide : ", "Falta la configuración o no es válida: ") + exception.Message);
        }

        var token = new EnvironmentOrWindowsCredentialStore().Read(SecretKeys.ForServer(config.ServerUrl));
        var secretReady = !string.IsNullOrWhiteSpace(token);
        var vlcPath = VlcLauncher.Resolve(config.VlcPath);
        var vlcReady = File.Exists(vlcPath) || !OperatingSystem.IsWindows();
        var vlcVersion = GetVlcVersion(vlcPath);
        var jellyfinConnected = false;
        string? serverVersion = null;
        string? jellyfinUser = null;
        var jellyfinCode = secretReady ? "jellyfin.unreachable" : "jellyfin.connection-missing";
        var jellyfinMessage = secretReady
            ? UiLanguage.Text("Server unreachable.", "Serveur non joignable.", "No se puede acceder al servidor.")
            : UiLanguage.Text("Jellyfin connection missing.", "Connexion Jellyfin absente.", "Falta la conexión con Jellyfin.");

        if (secretReady)
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            (jellyfinConnected, jellyfinUser, jellyfinCode, jellyfinMessage) = await CheckJellyfinConnectionAsync(
                new JellyfinClient(http, config.ServerUrl, token!, config.DeviceId), cancellationToken);
            if (jellyfinConnected)
                serverVersion = await ReadVersionAsync(http, config.ServerUrl, cancellationToken);
        }

        var (protocolReady, nativeMessagingReady) = BrowserIntegration();
        var heartbeat = ExtensionHeartbeat.Read();
        var extensionActive = ExtensionHeartbeat.IsActive(heartbeat);

        var findings = new List<BridgeHealthFinding>();
        if (!secretReady)
            findings.Add(Finding(
                "jellyfin", "jellyfin.connection-missing", "error",
                "The saved Jellyfin connection is missing.",
                "La connexion Jellyfin enregistrée est absente.",
                "No hay ninguna conexión guardada de Jellyfin.",
                "Run the installer and authorize a new Quick Connect code.",
                "Relancez l’installateur et autorisez un nouveau code Quick Connect.",
                "Abre el instalador y autoriza un nuevo código de Quick Connect."));
        else if (jellyfinCode == "jellyfin.authentication-required")
            findings.Add(Finding(
                "jellyfin", jellyfinCode, "error",
                "Jellyfin no longer accepts the saved connection.",
                "Jellyfin n’accepte plus la connexion enregistrée.",
                "Jellyfin ya no acepta la conexión guardada.",
                "Connect to Jellyfin again and authorize a new Quick Connect code.",
                "Reconnectez-vous à Jellyfin et autorisez un nouveau code Quick Connect.",
                "Vuelve a conectarte a Jellyfin y autoriza un nuevo código de Quick Connect."));
        else if (!jellyfinConnected)
            findings.Add(Finding(
                "jellyfin", jellyfinCode, "error",
                "Jellyfin could not be contacted with the saved connection.",
                "Jellyfin ne répond pas avec la connexion enregistrée.",
                "No se pudo acceder a Jellyfin con la conexión guardada.",
                "Check the server address and network, then try again. Change server only if the address is wrong.",
                "Vérifiez l’adresse et le réseau, puis réessayez. Changez de serveur uniquement si l’adresse est incorrecte.",
                "Comprueba la red y la dirección del servidor. Vuelve a intentarlo y cambia de servidor solo si la dirección es incorrecta."));

        if (!vlcReady)
        {
            var configuredPathMissing = !string.IsNullOrWhiteSpace(config.VlcPath);
            findings.Add(Finding(
                "vlc",
                configuredPathMissing ? "vlc.configured-path-missing" : "vlc.not-found",
                "error",
                configuredPathMissing ? "The configured VLC path no longer exists." : "VLC was not found on this PC.",
                configuredPathMissing ? "Le chemin VLC enregistré n’existe plus." : "VLC est introuvable sur ce PC.",
                configuredPathMissing ? "La ruta guardada de VLC ya no existe." : "No se encontró VLC en este PC.",
                "Select the installed vlc.exe in Playback settings.",
                "Sélectionnez le fichier vlc.exe installé dans les réglages de lecture.",
                "Selecciona el archivo vlc.exe en los ajustes de reproducción."));
        }

        if (!protocolReady || !nativeMessagingReady)
            findings.Add(Finding(
                "browser", "browser.integration-missing", "error",
                "The Windows connection with the browser is incomplete.",
                "La connexion Windows avec le navigateur est incomplète.",
                "La conexión de Windows con el navegador está incompleta.",
                "Select Repair, then fully reload Jellyfin.",
                "Cliquez sur Réparer, puis rechargez complètement Jellyfin.",
                "Pulsa Reparar navegador y recarga Jellyfin."));
        else if (!extensionActive && heartbeat is null)
            findings.Add(Finding(
                "browser", "browser.extension-inactive", "warning",
                "The extension has not contacted the Bridge recently.",
                "L’extension n’a pas contacté le Bridge récemment.",
                "La extensión no se ha comunicado con el Bridge recientemente.",
                "Open a Jellyfin page and reload it, then refresh this diagnostic.",
                "Ouvrez une page Jellyfin et rechargez-la, puis actualisez ce diagnostic.",
                "Abre una página de Jellyfin, recárgala y actualiza el diagnóstico."));

        var ready = jellyfinConnected && vlcReady && protocolReady &&
            nativeMessagingReady && (extensionActive || heartbeat is not null);
        return new BridgeHealthStatus(
            BridgeVersion.Current, BridgeConfig.DefaultPath, true, config.ServerUrl, secretReady,
            jellyfinConnected, jellyfinUser, jellyfinMessage, vlcReady, vlcPath, vlcVersion,
            protocolReady, nativeMessagingReady, extensionActive, heartbeat?.Version,
            heartbeat?.LastSeenUtc, config.PlaybackMode, BridgeLog.FilePath, ready, findings) { JellyfinVersion = serverVersion };
    }

    // Baselines shipped with the Bridge, not a network request to a third party.
    internal static bool OlderThan(string? raw, Version baseline)
    {
        if (!Version.TryParse(raw?.Replace(',', '.'), out var version)) return false;
        return new Version(version.Major, version.Minor, Math.Max(0, version.Build)) < baseline;
    }

    internal static async Task<string?> ReadVersionAsync(HttpClient http, string serverUrl, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            using var response = await http.GetAsync(serverUrl.TrimEnd('/') + "/System/Info/Public", limit.Token);
            if (!response.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(limit.Token));
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("Version", out var value) && value.ValueKind == JsonValueKind.String &&
                Version.TryParse(value.GetString(), out var parsed)) return parsed.ToString();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
        catch (Exception error) when (error is JsonException or HttpRequestException or IOException) { }
        return null;
    }

    internal static async Task<(bool Connected, string? UserName, string Code, string Message)> CheckJellyfinConnectionAsync(
        JellyfinClient client, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await client.GetCurrentUserAsync(cancellationToken);
            return (true, user.Name, "jellyfin.ready", UiLanguage.Text(
                $"Connected as {user.Name}.", $"Connecté en tant que {user.Name}.", $"Sesión iniciada como {user.Name}."));
        }
        catch (HttpRequestException exception) when (exception.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            return (false, null, "jellyfin.authentication-required", UiLanguage.Text(
                "Jellyfin no longer accepts the saved connection. Connect again using Quick Connect.",
                "Jellyfin n’accepte plus la connexion enregistrée. Reconnectez-vous avec Quick Connect.",
                "Jellyfin ya no acepta la conexión guardada. Vuelve a conectarte con Quick Connect."));
        }
        catch (TaskCanceledException exception)
        {
            return (false, null, "jellyfin.timeout", UiLanguage.Text(
                "Server response timed out: ", "Délai de réponse du serveur dépassé : ", "El servidor no respondió a tiempo: ") + exception.Message);
        }
        catch (HttpRequestException exception)
        {
            return (false, null, "jellyfin.unreachable", UiLanguage.Text(
                "Server unreachable: ", "Serveur injoignable : ", "No se puede acceder al servidor: ") + exception.Message);
        }
        catch (Exception exception)
        {
            return (false, null, "jellyfin.connection-refused", UiLanguage.Text(
                "Connection refused: ", "Connexion refusée : ", "Conexión rechazada: ") + exception.Message);
        }
    }

    private static bool IsValidNativeManifest(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;
            var executable = root.GetProperty("path").GetString();
            var origins = root.GetProperty("allowed_origins").EnumerateArray()
                .Select(value => value.GetString()).Where(value => value is not null).ToHashSet();
            return !string.IsNullOrWhiteSpace(executable) && File.Exists(executable) &&
                BridgeLinks.AllowedExtensionIds.All(id => origins.Contains($"chrome-extension://{id}/"));
        }
        catch { return false; }
    }

    private static string? GetVlcVersion(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        try
        {
            var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
            return string.IsNullOrWhiteSpace(info.ProductVersion) ? info.FileVersion : info.ProductVersion.Replace(',', '.');
        }
        catch { return null; }
    }

    private static BridgeHealthFinding Finding(
        string component,
        string code,
        string severity,
        string englishMessage,
        string frenchMessage,
        string spanishMessage,
        string englishAction,
        string frenchAction,
        string spanishAction) => new(
            component,
            code,
            severity,
            UiLanguage.Text(englishMessage, frenchMessage, spanishMessage),
            UiLanguage.Text(englishAction, frenchAction, spanishAction));

    private static (bool Protocol, bool Native) BrowserIntegration()
    {
        var protocolReady = false;
        var nativeMessagingReady = false;
        if (OperatingSystem.IsWindows())
        {
            using (var protocol = Registry.CurrentUser.OpenSubKey(@"Software\Classes\jellyfin-vlc\shell\open\command"))
                protocolReady = !string.IsNullOrWhiteSpace(protocol?.GetValue(null)?.ToString());

            using var host = Registry.CurrentUser.OpenSubKey(
                @"Software\Google\Chrome\NativeMessagingHosts\local.jellyfin_vlc_bridge");
            var manifestPath = host?.GetValue(null)?.ToString();
            nativeMessagingReady = IsValidNativeManifest(manifestPath);
        }

        return (protocolReady, nativeMessagingReady);
    }

    private static BridgeHealthStatus Empty(string message)
    {
        var path = VlcLauncher.Resolve(null);
        var (protocol, native) = BrowserIntegration();
        var heartbeat = ExtensionHeartbeat.Read();
        return new BridgeHealthStatus(
            BridgeVersion.Current, BridgeConfig.DefaultPath, false, null, false, false, null,
            message, File.Exists(path), path, GetVlcVersion(path), protocol, native, ExtensionHeartbeat.IsActive(heartbeat),
            heartbeat?.Version, heartbeat?.LastSeenUtc, "http", BridgeLog.FilePath, false,
            [
                Finding(
                    "configuration", "configuration.invalid", "error",
                    "The local configuration is missing or invalid.",
                    "La configuration locale est absente ou invalide.",
                    "Falta la configuración local o no es válida.",
                    "Open the Bridge and connect Jellyfin with Quick Connect.",
                    "Ouvrez le Bridge et connectez Jellyfin avec Quick Connect.",
                    "Abre el Bridge y conecta Jellyfin con Quick Connect.")
            ]);
    }
}
