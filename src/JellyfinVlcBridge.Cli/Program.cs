using JellyfinVlcBridge.Core;
using Microsoft.Win32;

return await MainAsync(args);

static async Task<int> MainAsync(string[] args)
{
    try
    {
        if (args.Length == 0) return Help();
        return args[0].ToLowerInvariant() switch
        {
            "setup" => await QuickSetupAsync(args[1..]),
            "setup-api" => await SetupApiAsync(),
            "configure" => Configure(args[1..]),
            "play" => await PlayAsync(args[1..]),
            "handle-uri" => await HandleUriAsync(args[1..]),
            "install-protocol" => InstallProtocol(),
            "doctor" => await DoctorAsync(),
            "playback-test" => await TestPlaybackAsync(args[1..]),
            "status" => await StatusAsync(args[1..]),
            "support-bundle" => await SupportBundleAsync(args[1..]),
            "repair" => Repair(),
            "version" or "--version" => ShowVersion(),
            "install-native-host" => InstallNativeHost(),
            "open-extension" => OpenExtensionPage(),
            "open-help" => OpenHelpPage(),
            "check-update" => await CheckUpdateAsync(args[1..]),
            "download-update" => await DownloadUpdateAsync(args[1..]),
            "uninstall-cleanup" => UninstallCleanup(args[1..]),
            _ when args.Any(x => x.StartsWith("chrome-extension://", StringComparison.OrdinalIgnoreCase)) => await NativeMessageAsync(args),
            _ when args[0].StartsWith("jellyfin-vlc:", StringComparison.OrdinalIgnoreCase) => await HandleUriAsync(args),
            _ => Help()
        };
    }
    catch (Exception exception)
    {
        BridgeLog.Error(exception.ToString());
        Console.Error.WriteLine($"Erreur : {exception.Message}");
        return 1;
    }
}

static async Task<int> QuickSetupAsync(string[] args)
{
    Console.WriteLine("Configuration Quick Connect de Jellyfin VLC Bridge");
    var server = Optional(args, "--server")?.Trim().TrimEnd('/');
    if (string.IsNullOrWhiteSpace(server))
    {
        Console.Write("Adresse du serveur Jellyfin (ex. http://192.168.1.25:8096) : ");
        server = (Console.ReadLine() ?? "").Trim().TrimEnd('/');
    }
    server = ServerAddress.Normalize(server);

    BridgeConfig? existing = null;
    if (File.Exists(BridgeConfig.DefaultPath))
    {
        try { existing = BridgeConfig.Load(); }
        catch (Exception exception)
        {
            BridgeLog.Warning("Configuration existante ignorée pendant Quick Connect : " + exception.Message);
        }
    }
    var deviceId = !string.IsNullOrWhiteSpace(existing?.DeviceId) ? existing.DeviceId : Guid.NewGuid().ToString("N");
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    var client = new JellyfinClient(http, server, "");
    var state = await client.InitiateQuickConnectAsync(deviceId);
    var codePath = Optional(args, "--code-path");
    if (!string.IsNullOrWhiteSpace(codePath))
    {
        var parent = Path.GetDirectoryName(Path.GetFullPath(codePath));
        if (!string.IsNullOrWhiteSpace(parent)) Directory.CreateDirectory(parent);
        File.WriteAllText(codePath, state.Code);
    }

    Console.WriteLine();
    Console.WriteLine($"CODE QUICK CONNECT : {state.Code}");
    Console.WriteLine();
    Console.WriteLine("Dans Jellyfin déjà connecté : Profil/Paramètres → Quick Connect → saisissez ce code.");
    Console.Write("Attente de l'autorisation");

    using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
    while (!state.Authenticated)
    {
        await Task.Delay(TimeSpan.FromSeconds(5), timeout.Token);
        state = await client.GetQuickConnectStateAsync(deviceId, state.Secret, timeout.Token);
        Console.Write(".");
    }
    Console.WriteLine();

    var authentication = await client.AuthenticateWithQuickConnectAsync(deviceId, state.Secret, timeout.Token);
    if (string.IsNullOrWhiteSpace(authentication.AccessToken) || authentication.User is null)
        throw new InvalidDataException("Jellyfin n'a pas retourné le jeton ou l'utilisateur attendu.");

    var updatedConfig = new BridgeConfig
    {
        ServerUrl = server,
        UserId = authentication.User.Id,
        DeviceId = deviceId,
        VlcPath = existing?.VlcPath,
        PlaybackMode = existing?.PlaybackMode ?? "http",
        PathMappings = existing?.PathMappings?.ToList() ?? [],
        ProgressSyncEnabled = existing?.ProgressSyncEnabled ?? true
    };
    // Les intégrations Windows ne dépendent ni du jeton ni de la configuration.
    // Les terminer d'abord garantit qu'un échec laisse l'ancienne connexion intacte.
    if (OperatingSystem.IsWindows())
    {
        InstallProtocol();
        InstallNativeHost();
    }
    var credentialStore = new EnvironmentOrWindowsCredentialStore(useEnvironment: false);
    var newSecretKey = SecretKeys.ForServer(server);
    ConnectionSettingsStore.Save(updatedConfig, authentication.AccessToken, credentialStore);
    if (existing is not null)
    {
        var previousSecretKey = SecretKeys.ForServer(existing.ServerUrl);
        if (!string.Equals(previousSecretKey, newSecretKey, StringComparison.Ordinal))
        {
            try { credentialStore.Delete(previousSecretKey); }
            catch (Exception exception)
            {
                BridgeLog.Warning("Ancien jeton Jellyfin non supprimé après le changement de serveur : " + exception.Message);
            }
        }
    }
    Console.WriteLine($"Appareil autorisé pour l'utilisateur « {authentication.User.Name} ».");
    Console.WriteLine("Configuration terminée.");
    return 0;
}

static async Task<int> SetupApiAsync()
{
    Console.WriteLine("Configuration guidée de Jellyfin VLC Bridge");
    Console.Write("Adresse du serveur Jellyfin (ex. http://192.168.1.25:8096) : ");
    var server = (Console.ReadLine() ?? "").Trim().TrimEnd('/');
    server = ServerAddress.Normalize(server);

    Console.Write("Nom de l'utilisateur Jellyfin (ex. Admin) : ");
    var userName = (Console.ReadLine() ?? "").Trim();
    if (string.IsNullOrWhiteSpace(userName)) throw new ArgumentException("Le nom utilisateur est obligatoire.");

    Console.Write("Clé API Jellyfin (saisie masquée) : ");
    var token = ReadSecret();
    if (string.IsNullOrWhiteSpace(token)) throw new ArgumentException("La clé API est obligatoire.");

    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    IReadOnlyList<UserInfo> users;
    try { users = await new JellyfinClient(http, server, token).GetUsersAsync(); }
    catch (HttpRequestException exception)
    {
        throw new InvalidOperationException("Connexion refusée par Jellyfin. Vérifiez l'adresse et la clé API.", exception);
    }
    var user = users.FirstOrDefault(x => x.Name.Equals(userName, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"Utilisateur « {userName} » introuvable. Utilisateurs visibles : {string.Join(", ", users.Select(x => x.Name))}");

    var updatedConfig = new BridgeConfig
    {
        ServerUrl = server,
        UserId = user.Id,
        PlaybackMode = "http"
    };
    ConnectionSettingsStore.Save(updatedConfig, token, new EnvironmentOrWindowsCredentialStore(useEnvironment: false));
    Console.WriteLine($"Serveur validé et utilisateur « {user.Name} » reconnu.");
    if (OperatingSystem.IsWindows())
    {
        InstallProtocol();
        InstallNativeHost();
    }
    Console.WriteLine("Configuration terminée. Lancez maintenant la commande doctor.");
    return 0;
}

static int Configure(string[] args)
{
    var server = ServerAddress.Normalize(Required(args, "--server"));
    var userId = Required(args, "--user-id");
    var mode = Optional(args, "--mode") ?? "http";
    if (mode is not ("http" or "smb")) throw new ArgumentException("--mode doit valoir http ou smb.");
    var mappings = Values(args, "--map").Select(ParseMapping).ToList();
    var config = new BridgeConfig
    {
        ServerUrl = server,
        UserId = userId,
        VlcPath = Optional(args, "--vlc"),
        PlaybackMode = mode,
        DeviceId = Guid.NewGuid().ToString("N"),
        PathMappings = mappings
    };
    config.Validate();

    Console.Write("Jeton API Jellyfin (saisie masquée, Entrée pour utiliser JELLYFIN_VLC_TOKEN) : ");
    var token = ReadSecret();
    if (!string.IsNullOrWhiteSpace(token))
        ConnectionSettingsStore.Save(config, token, new EnvironmentOrWindowsCredentialStore(useEnvironment: false));
    else config.Save();
    Console.WriteLine($"Configuration enregistrée dans {BridgeConfig.DefaultPath}");
    return 0;
}

static async Task<int> HandleUriAsync(string[] args)
{
    if (args.Length != 1) throw new ArgumentException("URI jellyfin-vlc manquante.");
    var uri = new Uri(args[0]);
    if (!uri.Scheme.Equals("jellyfin-vlc", StringComparison.OrdinalIgnoreCase) || uri.Host != "play")
        throw new ArgumentException("URI Jellyfin VLC invalide.");
    var query = ParseQuery(uri.Query);
    if (!query.TryGetValue("itemId", out var itemId) || string.IsNullOrWhiteSpace(itemId))
        throw new ArgumentException("itemId manque dans l'URI.");
    var playArgs = new List<string> { "--item", itemId };
    if (query.TryGetValue("scope", out var scope)) playArgs.AddRange(["--scope", scope]);
    if (query.TryGetValue("start", out var start)) playArgs.AddRange(["--start", start]);
    if (query.TryGetValue("mediaSourceId", out var mediaSourceId))
        playArgs.AddRange(["--media-source", ValidateOptionalIdentifier(mediaSourceId, "version de média")!]);
    return await PlayAsync([.. playArgs]);
}

static async Task<int> PlayAsync(string[] args, Func<Task>? onStarted = null)
{
    var itemId = ValidateItemId(Required(args, "--item"));
    var scope = PlaybackQueueResolver.ParseScope(Optional(args, "--scope"));
    var restartFirst = ParseStartMode(Optional(args, "--start"));
    var selectedMediaSourceId = ValidateOptionalIdentifier(Optional(args, "--media-source"), "version de média");
    var dryRun = args.Contains("--dry-run");
    var (config, token) = PlaybackCheck.Connection();
    var vlc = dryRun ? VlcLauncher.Resolve(config.VlcPath) : PlaybackCheck.Player(config);

    using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    var jellyfin = new JellyfinClient(http, config.ServerUrl, token, config.DeviceId);
    var selected = await jellyfin.GetItemAsync(config.UserId, itemId);
    var queue = await PlaybackQueueResolver.ResolveAsync(jellyfin, config.UserId, selected, scope);
    if (queue.Count == 0)
        throw new PlaybackException("empty_queue", "Cet élément ne contient aucun média lisible.");

    if (queue.Count > 1)
    {
        var groupName = selected.Type?.Equals("BoxSet", StringComparison.OrdinalIgnoreCase) == true
            ? "collection"
            : "série";
        Console.WriteLine($"Lecture de la {groupName} : {queue.Count} médias à partir de {EpisodeLabel(queue[0])}.");
    }

    if (queue.Count == 1)
    {
        await PlayResolvedItemAsync(
            vlc, config, token, http, jellyfin, queue[0], selectedMediaSourceId, dryRun, restartFirst, onStarted);
        return 0;
    }

    if (dryRun)
        for (var index = 0; index < queue.Count; index++)
            await PlayResolvedItemAsync(
                vlc, config, token, http, jellyfin, queue[index], null, true, restartFirst && index == 0);
    else
        await PlayQueueAsync(vlc, config, token, http, jellyfin, queue, restartFirst, onStarted);
    return 0;
}

static async Task<int> InspectPlaybackAsync(string itemId, PlaybackScope scope)
{
    var (config, token) = PlaybackCheck.Connection();

    using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    var jellyfin = new JellyfinClient(http, config.ServerUrl, token, config.DeviceId);
    var selected = await jellyfin.GetItemAsync(config.UserId, itemId);
    var queue = await PlaybackQueueResolver.ResolveAsync(jellyfin, config.UserId, selected, scope);
    var firstResumeTicks = queue.FirstOrDefault()?.UserData?.PlaybackPositionTicks ?? 0;
    var totalDurationTicks = queue.Sum(item => Math.Max(0, item.RunTimeTicks ?? 0));
    var firstItem = queue.FirstOrDefault();
    var mediaSources = queue.Count == 1
        ? (firstItem?.MediaSources ?? [])
            .Where(source => !string.IsNullOrWhiteSpace(source.Id))
            .Select((source, index) => new
            {
                id = PreviewText(source.Id!, 256),
                label = PreviewText(MediaSourceSelector.Label(source, index))
            })
            .ToArray()
        : [];

    await WriteNativeResponseAsync(new
    {
        accepted = true,
        type = "inspection",
        bridgeVersion = BridgeVersion.Current,
        itemType = selected.Type ?? "Video",
        title = PreviewText(selected.Name ?? "Lecture Jellyfin"),
        scope = ScopeValue(scope),
        totalCount = queue.Count,
        totalDurationSeconds = totalDurationTicks / TimeSpan.TicksPerSecond,
        hasResume = firstResumeTicks > 0,
        resumeSeconds = firstResumeTicks / TimeSpan.TicksPerSecond,
        mediaSources,
        items = queue.Take(100).Select(item => new
        {
            id = PreviewText(item.Id, 256),
            label = PreviewText(EpisodeLabel(item)),
            resumeSeconds = Math.Max(0, item.UserData?.PlaybackPositionTicks ?? 0) / TimeSpan.TicksPerSecond,
            durationSeconds = Math.Max(0, item.RunTimeTicks ?? 0) / TimeSpan.TicksPerSecond,
            played = item.UserData?.Played == true
        }).ToArray()
    });
    return 0;
}

static async Task PlayQueueAsync(
    string vlc,
    BridgeConfig config,
    string token,
    HttpClient http,
    JellyfinClient jellyfin,
    IReadOnlyList<ItemInfo> queue,
    bool restartFirst,
    Func<Task>? onStarted = null)
{
    AuthenticatedStreamProxy? proxy = null;
    var playlist = new List<PlaybackMedia>();
    try
    {
        for (var index = 0; index < queue.Count; index++)
        {
            var item = queue[index];
            var mediaSourceId = item.MediaSources?.FirstOrDefault()?.Id;
            var resumeTicks = restartFirst && index == 0 ? 0 : item.UserData?.PlaybackPositionTicks ?? 0;
            var resumeAt = resumeTicks > 0 ? TimeSpan.FromTicks(resumeTicks) : (TimeSpan?)null;
            string media;
            if (config.PlaybackMode == "smb")
            {
                var sourcePath = item.Path ?? item.MediaSources?.FirstOrDefault()?.Path
                    ?? throw new InvalidDataException($"Aucun chemin disponible pour {EpisodeLabel(item)}.");
                media = MapShare(sourcePath, config.PathMappings);
            }
            else
            {
                // Let Jellyfin select the default source for each item. A source id obtained
                // from a grouped listing can be incomplete on some server versions.
                var upstream = $"{config.ServerUrl}/Videos/{Uri.EscapeDataString(item.Id)}/stream?static=true";
                if (proxy is null)
                {
                    proxy = new AuthenticatedStreamProxy(http, upstream, token);
                    media = proxy.Start();
                }
                else media = proxy.AddStream(upstream);
            }
            playlist.Add(new PlaybackMedia(item, mediaSourceId, media, resumeAt));
        }

        Console.WriteLine("Liste de lecture VLC préparée ; les médias s'enchaîneront dans la même fenêtre.");
        if (config.ProgressSyncEnabled)
            await RunVlcPlaylistWithSyncAsync(vlc, playlist, jellyfin, onStarted);
        else
            await RunVlcWithoutSyncAsync(vlc, playlist.Select(item => new VlcLaunchItem(item.Media, item.ResumeAt)).ToList(), onStarted);
    }
    finally
    {
        if (proxy is not null) await proxy.DisposeAsync();
    }
}

static async Task<PlaybackRunResult> PlayResolvedItemAsync(
    string vlc,
    BridgeConfig config,
    string token,
    HttpClient http,
    JellyfinClient jellyfin,
    ItemInfo item,
    string? selectedMediaSourceId,
    bool dryRun,
    bool restart,
    Func<Task>? onStarted = null)
{
    var itemId = item.Id;
    MediaSourceInfo? mediaSource;
    try { mediaSource = MediaSourceSelector.Select(item, selectedMediaSourceId); }
    catch (InvalidDataException) when (!string.IsNullOrEmpty(selectedMediaSourceId))
    {
        throw new PlaybackException("source_changed", "Choisissez à nouveau la version du média.");
    }
    var mediaSourceId = mediaSource?.Id;
    var resumeTicks = restart ? 0 : item.UserData?.PlaybackPositionTicks ?? 0;
    var resumeAt = resumeTicks > 0 ? TimeSpan.FromTicks(resumeTicks) : (TimeSpan?)null;

    async Task<PlaybackRunResult> LaunchAsync(string media)
    {
        if (dryRun) return new PlaybackRunResult(true, resumeTicks, 0);
        if (config.ProgressSyncEnabled)
            return await RunVlcWithSyncAsync(vlc, media, resumeAt, jellyfin, itemId, mediaSourceId, onStarted);
        await RunVlcWithoutSyncAsync(vlc, [new VlcLaunchItem(media, resumeAt)], onStarted);
        return new PlaybackRunResult(false, resumeTicks, 0);
    }

    if (config.PlaybackMode == "smb")
    {
        var sourcePath = mediaSource?.Path ??
            (string.IsNullOrWhiteSpace(selectedMediaSourceId) ? item.Path : null)
            ?? throw new InvalidDataException("Jellyfin n'a retourné aucun chemin pour ce média.");
        var media = MapShare(sourcePath, config.PathMappings);
        Console.WriteLine($"VLC ouvrira le partage : {media}");
        return await LaunchAsync(media);
    }

    var mediaSourceQuery = string.IsNullOrWhiteSpace(mediaSourceId) ? "" : $"&MediaSourceId={Uri.EscapeDataString(mediaSourceId)}";
    var upstream = $"{config.ServerUrl}/Videos/{Uri.EscapeDataString(itemId)}/stream?static=true{mediaSourceQuery}";
    await using var proxy = new AuthenticatedStreamProxy(http, upstream, token);
    var localUrl = proxy.Start();
    Console.WriteLine("VLC ouvrira un relais local authentifié (le jeton ne figure pas dans l'URL ni la ligne de commande). ");
    return await LaunchAsync(localUrl);
}

static string MapShare(string path, IEnumerable<PathMapping> mappings)
{
    try { return PathMapper.Map(path, mappings); }
    catch (InvalidOperationException)
    {
        throw new PlaybackException("share_missing", "Vérifiez les correspondances SMB dans les réglages de lecture.");
    }
}

static async Task RunVlcWithoutSyncAsync(string vlc, IReadOnlyList<VlcLaunchItem> media, Func<Task>? onStarted)
{
    using var process = VlcLauncher.StartPlaylist(vlc, media);
    if (onStarted is not null) await onStarted();
    BridgeLog.Info($"Lecture VLC sans synchronisation count={media.Count}");
    await process.WaitForExitAsync();
}

static async Task<PlaybackRunResult> RunVlcWithSyncAsync(
    string vlc,
    string media,
    TimeSpan? resumeAt,
    JellyfinClient jellyfin,
    string itemId,
    string? mediaSourceId,
    Func<Task>? onStarted = null)
{
    var controlOptions = VlcControlOptions.Create();
    var playSessionId = Guid.NewGuid().ToString("N");
    using var process = VlcLauncher.Start(vlc, media, resumeAt, controlOptions);
    BridgeLog.Info($"Lecture démarrée item={itemId} repriseTicks={resumeAt?.Ticks ?? 0}");
    using var controller = new VlcController(controlOptions);
    long lastPositionTicks = resumeAt?.Ticks ?? 0;
    long durationTicks = 0;
    var reportingStarted = false;
    var failed = false;

    try
    {
        var initial = await WaitForActiveMediaAsync(controller, process, onStarted, TimeSpan.FromSeconds(20), requirePlaylistId: false);
        lastPositionTicks = Math.Max(lastPositionTicks, initial.PositionTicks);
        durationTicks = Math.Max(durationTicks, initial.DurationTicks);
        reportingStarted = await TryReportPlaybackStartedAsync(
            jellyfin, itemId, mediaSourceId, playSessionId, lastPositionTicks);
        Console.WriteLine(resumeAt is { TotalSeconds: > 0 }
            ? $"Reprise Jellyfin à {resumeAt.Value:hh\\:mm\\:ss} ; synchronisation active."
            : "Synchronisation de progression Jellyfin active.");
        if (!reportingStarted)
            Console.WriteLine("Jellyfin est momentanément indisponible ; la synchronisation réessaiera pendant la lecture.");

        // VLC is local. Keep a recent stop position even on a short viewing,
        // without increasing Jellyfin's ten-second progress reporting rate.
        var exited = process.WaitForExitAsync();
        var lastReport = System.Diagnostics.Stopwatch.StartNew();
        var lastPaused = initial.IsPaused;
        while (!exited.IsCompleted)
        {
            if (await Task.WhenAny(exited, Task.Delay(1000)) == exited) break;
            try
            {
                var status = await controller.GetStatusAsync();
                // VLC clears its time while stopping or loading. This is not a
                // seek to the beginning and must not erase the resume point.
                if (!status.IsActive || (status.PositionTicks == 0 && lastPositionTicks > 0)) continue;
                lastPositionTicks = status.PositionTicks;
                durationTicks = Math.Max(durationTicks, status.DurationTicks);
                if (lastReport.Elapsed < TimeSpan.FromSeconds(10) && lastPaused == status.IsPaused) continue;
                lastPaused = status.IsPaused;
                lastReport.Restart();
                var volume = Math.Clamp((int)Math.Round(status.Volume / 2.56), 0, 100);
                if (!reportingStarted)
                    reportingStarted = await TryReportPlaybackStartedAsync(
                        jellyfin, itemId, mediaSourceId, playSessionId, lastPositionTicks);
                if (reportingStarted)
                    await TryReportPlaybackProgressAsync(
                        jellyfin, itemId, mediaSourceId, playSessionId,
                        lastPositionTicks, status.IsPaused, volume);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                // VLC can briefly stop answering while seeking or closing; the next poll retries.
            }
        }
        await process.WaitForExitAsync();
        failed = process.ExitCode != 0;
    }
    catch (Exception exception) when (exception is not PlaybackException)
    {
        failed = process.HasExited && process.ExitCode != 0;
        Console.Error.WriteLine($"Avertissement : suivi de progression indisponible ({exception.Message}). La lecture VLC continue.");
        BridgeLog.Warning($"Suivi indisponible item={itemId}: {exception.Message}");
        if (!process.HasExited) await process.WaitForExitAsync();
    }
    finally
    {
        if (reportingStarted)
            await TryReportPlaybackStoppedAsync(
                jellyfin, itemId, mediaSourceId, playSessionId, lastPositionTicks, failed);
        BridgeLog.Info($"Lecture terminée item={itemId} positionTicks={lastPositionTicks} failed={failed}");
    }
    return new PlaybackRunResult(
        PlaybackQueueResolver.ShouldContinue(lastPositionTicks, durationTicks, failed),
        lastPositionTicks,
        durationTicks);
}

static async Task RunVlcPlaylistWithSyncAsync(
    string vlc,
    IReadOnlyList<PlaybackMedia> playlist,
    JellyfinClient jellyfin,
    Func<Task>? onStarted = null)
{
    var controlOptions = VlcControlOptions.Create();
    using var process = VlcLauncher.StartPlaylist(
        vlc,
        playlist.Select(item => new VlcLaunchItem(item.Media, item.ResumeAt)).ToList(),
        controlOptions);
    using var controller = new VlcController(controlOptions);
    var media = playlist.Select(item => item.Media).ToArray();
    VlcPlaylistSnapshot? snapshot = null;
    var currentIndex = -1;
    var playSessionId = Guid.NewGuid().ToString("N");
    var lastPlaylistId = -1;
    long lastPositionTicks = 0;
    var reportingStarted = false;
    var failed = false;
    var nextProgressReport = DateTime.UtcNow;
    BridgeLog.Info($"Liste VLC démarrée count={playlist.Count} premierItem={playlist[0].Item.Id}");

    async Task UpdatePlaybackAsync(VlcStatus status)
    {
        // Between two entries VLC briefly reports stopped/time=0. Keep the last
        // known position instead of clearing the resume point of the old item.
        if (status.CurrentPlaylistId < 0 || !status.IsActive) return;
        if (status.CurrentPlaylistId != lastPlaylistId || currentIndex < 0)
        {
            if (reportingStarted && currentIndex >= 0)
                await TryReportPlaybackStoppedAsync(
                    jellyfin, playlist[currentIndex].Item.Id, playlist[currentIndex].MediaSourceId,
                    playSessionId, lastPositionTicks, false);
            reportingStarted = false;
            currentIndex = -1;
            lastPlaylistId = status.CurrentPlaylistId;
            var resolvedIndex = snapshot?.FindMediaIndex(lastPlaylistId, media) ?? -1;
            if (resolvedIndex < 0)
            {
                // Refresh when entries were added or VLC had not finished
                // building its playlist. Never infer identity from play order.
                try { snapshot = await controller.GetPlaylistAsync(); }
                catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
                {
                    return;
                }
                resolvedIndex = snapshot.FindMediaIndex(lastPlaylistId, media);
            }
            if (resolvedIndex < 0) return;
            currentIndex = resolvedIndex;
            playSessionId = Guid.NewGuid().ToString("N");
            lastPositionTicks = status.PositionTicks > 0
                ? status.PositionTicks : playlist[currentIndex].ResumeAt?.Ticks ?? 0;
            nextProgressReport = DateTime.MinValue;
            Console.WriteLine($"Lecture : {EpisodeLabel(playlist[currentIndex].Item)}");
            BridgeLog.Info($"Média VLC identifié item={playlist[currentIndex].Item.Id} session={playSessionId}");
        }

        if (status.PositionTicks > 0) lastPositionTicks = status.PositionTicks;
        if (DateTime.UtcNow < nextProgressReport) return;
        var volume = Math.Clamp((int)Math.Round(status.Volume / 2.56), 0, 100);
        if (!reportingStarted)
            reportingStarted = await TryReportPlaybackStartedAsync(
                jellyfin, playlist[currentIndex].Item.Id, playlist[currentIndex].MediaSourceId,
                playSessionId, lastPositionTicks);
        if (reportingStarted)
            await TryReportPlaybackProgressAsync(
                jellyfin, playlist[currentIndex].Item.Id, playlist[currentIndex].MediaSourceId,
                playSessionId, lastPositionTicks, status.IsPaused, volume);
        nextProgressReport = DateTime.UtcNow + TimeSpan.FromSeconds(10);
    }

    try
    {
        var initial = await WaitForActiveMediaAsync(controller, process, onStarted, TimeSpan.FromSeconds(20));
        await UpdatePlaybackAsync(initial);

        var exited = process.WaitForExitAsync();
        while (!exited.IsCompleted)
        {
            if (await Task.WhenAny(exited, Task.Delay(2000)) == exited) break;
            VlcStatus status;
            try { status = await controller.GetStatusAsync(); }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) { continue; }

            await UpdatePlaybackAsync(status);
        }
        await process.WaitForExitAsync();
        failed = process.ExitCode != 0;
    }
    catch (Exception exception) when (exception is not PlaybackException)
    {
        failed = process.HasExited && process.ExitCode != 0;
        Console.Error.WriteLine($"Avertissement : suivi de la liste indisponible ({exception.Message}). La liste VLC continue.");
        BridgeLog.Warning($"Suivi de liste indisponible index={currentIndex}: {exception.Message}");
        if (!process.HasExited) await process.WaitForExitAsync();
    }
    finally
    {
        if (reportingStarted && currentIndex >= 0 && currentIndex < playlist.Count)
            await TryReportPlaybackStoppedAsync(
                jellyfin,
                playlist[currentIndex].Item.Id,
                playlist[currentIndex].MediaSourceId,
                playSessionId,
                lastPositionTicks,
                failed);
        BridgeLog.Info($"Liste VLC terminée index={currentIndex} positionTicks={lastPositionTicks} failed={failed}");
    }
}

static async Task<bool> TryReportPlaybackStartedAsync(
    JellyfinClient jellyfin,
    string itemId,
    string? mediaSourceId,
    string playSessionId,
    long positionTicks)
{
    try
    {
        await jellyfin.ReportPlaybackStartedAsync(itemId, mediaSourceId, playSessionId, positionTicks);
        BridgeLog.Info($"Synchronisation active item={itemId} session={playSessionId}");
        return true;
    }
    catch (Exception exception)
    {
        BridgeLog.Warning($"Démarrage de synchronisation différé item={itemId}: {exception.Message}");
        return false;
    }
}

static async Task TryReportPlaybackProgressAsync(
    JellyfinClient jellyfin,
    string itemId,
    string? mediaSourceId,
    string playSessionId,
    long positionTicks,
    bool paused,
    int? volume)
{
    try
    {
        await jellyfin.ReportPlaybackProgressAsync(
            itemId, mediaSourceId, playSessionId, positionTicks, paused, volume);
    }
    catch (Exception exception)
    {
        BridgeLog.Warning($"Progression non envoyée item={itemId}: {exception.Message}");
    }
}

static async Task TryReportPlaybackStoppedAsync(
    JellyfinClient jellyfin,
    string itemId,
    string? mediaSourceId,
    string playSessionId,
    long positionTicks,
    bool failed)
{
    try
    {
        await jellyfin.ReportPlaybackStoppedAsync(
            itemId, mediaSourceId, playSessionId, positionTicks, failed);
    }
    catch (Exception exception)
    {
        BridgeLog.Warning($"Position finale non envoyée item={itemId}: {exception.Message}");
    }
}

static async Task<VlcStatus> WaitForActiveMediaAsync(
    VlcController controller,
    System.Diagnostics.Process process,
    Func<Task>? onStarted,
    TimeSpan timeout,
    bool requirePlaylistId = true)
{
    var deadline = DateTime.UtcNow + timeout;
    Exception? lastError = null;
    while (DateTime.UtcNow < deadline && !process.HasExited)
    {
        try
        {
            var status = await controller.GetStatusAsync();
            if ((!requirePlaylistId || status.CurrentPlaylistId >= 0) && status.IsActive)
            {
                if (onStarted is not null) await onStarted();
                return status;
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            lastError = exception;
        }
        await Task.Delay(300);
    }
    if (process.HasExited)
        throw new PlaybackException("vlc_exited", "VLC s’est fermé avant de confirmer la lecture.");
    // With the control endpoint unavailable the process may still be playing.
    // Preserve playback and acknowledge it once, without offering a second launch.
    if (onStarted is not null) await onStarted();
    throw new TimeoutException("VLC n'a pas chargé le premier média de la liste.", lastError);
}

static string EpisodeLabel(ItemInfo item)
{
    var number = item.ParentIndexNumber is { } season && item.IndexNumber is { } episode
        ? $"S{season:00}E{episode:00} — "
        : "";
    return number + (item.Name ?? item.Id);
}

static string PreviewText(string value, int maximumLength = 240)
{
    var normalized = value.Replace('\r', ' ').Replace('\n', ' ').Trim();
    return normalized.Length <= maximumLength
        ? normalized
        : normalized[..maximumLength] + "…";
}

static int InstallProtocol()
{
    if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Installation automatique disponible sur Windows uniquement.");
    var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Chemin de l'exécutable introuvable.");
    using var key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\jellyfin-vlc");
    key.SetValue(null, "URL:Jellyfin VLC Bridge Protocol");
    key.SetValue("URL Protocol", "");
    using var command = key.CreateSubKey(@"shell\open\command");
    command.SetValue(null, $"\"{executable}\" handle-uri \"%1\"");
    Console.WriteLine("Protocole jellyfin-vlc:// enregistré pour l'utilisateur actuel.");
    return 0;
}

static int InstallNativeHost()
{
    if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Messagerie native automatique disponible sur Windows uniquement.");
    const string hostName = "local.jellyfin_vlc_bridge";
    var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Chemin de l'exécutable introuvable.");
    var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JellyfinVlcBridge");
    Directory.CreateDirectory(directory);
    var manifestPath = Path.Combine(directory, "native-messaging-host.json");
    var manifest = new
    {
        name = hostName,
        description = "Jellyfin VLC Bridge Native Host",
        path = executable,
        type = "stdio",
        allowed_origins = BridgeLinks.AllowedExtensionIds.Select(id => $"chrome-extension://{id}/").ToArray()
    };
    File.WriteAllText(manifestPath, System.Text.Json.JsonSerializer.Serialize(manifest, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

    foreach (var registryPath in new[]
    {
        $@"Software\Google\Chrome\NativeMessagingHosts\{hostName}",
        $@"Software\Microsoft\Edge\NativeMessagingHosts\{hostName}"
    })
    {
        using var key = Registry.CurrentUser.CreateSubKey(registryPath);
        key.SetValue(null, manifestPath);
    }
    Console.WriteLine("Communication directe avec Chrome/Edge enregistrée.");
    return 0;
}

static int OpenExtensionPage()
{
    OpenWebPage(BridgeLinks.ChromeWebStoreUrl);
    return 0;
}

static int OpenHelpPage()
{
    OpenWebPage(BridgeLinks.GitHubIssuesUrl);
    return 0;
}

static void OpenWebPage(string url) => System.Diagnostics.Process.Start(
    new System.Diagnostics.ProcessStartInfo { FileName = url, UseShellExecute = true });

static async Task<int> CheckUpdateAsync(string[] args)
{
    if (!args.Contains("--json")) throw new ArgumentException("Utilisez check-update --json.");
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
    var update = await new GitHubUpdateService(http).CheckAsync();
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(update,
        new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase }));
    return 0;
}

static async Task<int> DownloadUpdateAsync(string[] args)
{
    if (!args.Contains("--json")) throw new ArgumentException("Utilisez download-update --json.");
    var directory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "JellyfinVlcBridge", "Updates");
    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
    var downloaded = await new GitHubUpdateService(http).DownloadLatestAsync(directory);
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(downloaded,
        new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase }));
    return 0;
}

static int UninstallCleanup(string[] args)
{
    if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Désinstallation automatique disponible sur Windows uniquement.");
    var purge = args.Contains("--purge");
    var isolatedRoot = Optional(args, "--isolated-test-root");
    var isolatedTest = !string.IsNullOrWhiteSpace(isolatedRoot);
    var isolatedTestRequested = Environment.GetEnvironmentVariable("JELLYFIN_VLC_BRIDGE_ISOLATED_TEST") == "1";
    if (isolatedTest != isolatedTestRequested)
        throw new InvalidOperationException("Le nettoyage isolé exige à la fois son indicateur et son dossier dédié.");

    if (!isolatedTest)
    {
        foreach (var registryPath in new[]
        {
            @"Software\Classes\jellyfin-vlc",
            @"Software\Google\Chrome\NativeMessagingHosts\local.jellyfin_vlc_bridge",
            @"Software\Microsoft\Edge\NativeMessagingHosts\local.jellyfin_vlc_bridge",
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall\JellyfinVlcBridge"
        }) Registry.CurrentUser.DeleteSubKeyTree(registryPath, false);
        using var runKey = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
        runKey?.DeleteValue("JellyfinVlcBridge", throwOnMissingValue: false);
    }

    var root = isolatedTest
        ? Path.GetFullPath(isolatedRoot!)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JellyfinVlcBridge");
    if (isolatedTest && !File.Exists(Path.Combine(root, ".jvb-isolated-test")))
        throw new InvalidOperationException("Le dossier de test isolé ne contient pas son marqueur de sécurité.");
    var nativeManifest = Path.Combine(root, "native-messaging-host.json");
    if (File.Exists(nativeManifest)) File.Delete(nativeManifest);
    var heartbeat = Path.Combine(root, "extension-heartbeat.json");
    if (File.Exists(heartbeat)) File.Delete(heartbeat);
    if (!isolatedTest)
    {
        var shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Jellyfin VLC Bridge - Diagnostic.lnk");
        if (File.Exists(shortcut)) File.Delete(shortcut);
        var startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Jellyfin VLC Bridge");
        if (Directory.Exists(startMenu)) Directory.Delete(startMenu, true);
    }

    if (purge)
    {
        var deletedSecrets = isolatedTest
            ? 0
            : new EnvironmentOrWindowsCredentialStore().DeleteByPrefix(SecretKeys.Prefix);
        var configPath = Path.Combine(root, "config.json");
        var preferencesPath = Path.Combine(root, "playback-preferences.json");
        if (File.Exists(configPath)) File.Delete(configPath);
        if (File.Exists(preferencesPath)) File.Delete(preferencesPath);
        Console.WriteLine($"Associations, configuration et secrets supprimés ({deletedSecrets} secret(s)).");
    }
    else Console.WriteLine("Application retirée ; configuration et jeton conservés pour une réinstallation.");
    return 0;
}

static async Task<int> NativeMessageAsync(string[] args)
{
    var responseSent = false;
    async Task AcceptPlaybackAsync()
    {
        await WriteNativeResponseAsync(new { accepted = true });
        responseSent = true;
    }

    try
    {
        return await HandleNativeMessageAsync(args, AcceptPlaybackAsync);
    }
    catch (Exception exception) when (!responseSent)
    {
        BridgeLog.Error(exception.ToString());
        // Only send fixed, actionable text to the page. Exception messages can
        // contain local paths or request URLs and belong in the local log.
        var errorCode = PlaybackException.Classify(exception);
        var error = errorCode switch
        {
            "authentication_required" => "Reconnectez le compte Jellyfin.",
            "access_denied" => "Accès au média refusé par Jellyfin.",
            "item_not_found" => "Média introuvable sur Jellyfin.",
            "vlc_missing" or "vlc_launch" => "Vérifiez VLC dans les réglages de lecture.",
            "server_timeout" or "server_unreachable" => "Vérifiez le réseau et l’adresse du serveur.",
            _ => "Vérifiez le diagnostic dans le centre de contrôle du Bridge."
        };
        await WriteNativeResponseAsync(new { accepted = false, errorCode, error, bridgeVersion = BridgeVersion.Current });
        return 1;
    }
}

static async Task<int> HandleNativeMessageAsync(string[] args, Func<Task> onStarted)
{
    var origin = args.FirstOrDefault(x => x.StartsWith("chrome-extension://", StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidDataException("Origine de l'extension absente.");
    var extensionId = origin["chrome-extension://".Length..].TrimEnd('/');
    if (!BridgeLinks.AllowedExtensionIds.Contains(extensionId))
        throw new InvalidDataException("Extension Chrome non autorisée.");

    var input = Console.OpenStandardInput();
    var lengthBytes = new byte[4];
    await ReadExactlyAsync(input, lengthBytes);
    var length = BitConverter.ToInt32(lengthBytes, 0);
    if (length is <= 0 or > 1024 * 1024) throw new InvalidDataException("Message navigateur invalide.");
    var payload = new byte[length];
    await ReadExactlyAsync(input, payload);
    using var document = System.Text.Json.JsonDocument.Parse(payload);
    var messageType = document.RootElement.TryGetProperty("type", out var typeProperty)
        ? typeProperty.GetString()
        : "play";
    var extensionVersion = document.RootElement.TryGetProperty("extensionVersion", out var versionProperty)
        ? versionProperty.GetString()
        : null;
    ExtensionHeartbeat.Record(extensionId, extensionVersion);

    if (messageType == "ping")
    {
        // Periodic tab heartbeats stay local. Only the extension popup requests these flags.
        if (document.RootElement.TryGetProperty("includeHealth", out var flag) &&
            flag.ValueKind == System.Text.Json.JsonValueKind.True)
        {
            var health = await BridgeDiagnostics.CheckAsync();
            await WriteNativeResponseAsync(new {
                accepted = true, type = "pong", bridgeVersion = BridgeVersion.Current,
                jellyfinConnected = health.JellyfinConnected, vlcReady = health.VlcReady,
                quickPlay = PlaybackPreferencesStore.LoadOrDefault().QuickPlay, supportsPlaybackTest = true,
                configured = health.Configured, reconnect = health.Findings.Any(f =>
                    f.Code is "jellyfin.authentication-required" or "jellyfin.connection-missing")
            });
            return 0;
        }
        await WriteNativeResponseAsync(new { accepted = true, type = "pong", bridgeVersion = BridgeVersion.Current });
        return 0;
    }
    if (messageType == "playback-test")
    {
        var result = await PlaybackCheck.RunAsync();
        await WriteNativeResponseAsync(new { accepted = result.Passed, errorCode = result.Code });
        return result.Passed ? 0 : 1;
    }
    if (messageType == "quick-play-save")
    {
        var quickPlay = document.RootElement.GetProperty("quickPlay").GetBoolean();
        var updated = PlaybackPreferencesStore.Update(current => current with { QuickPlay = quickPlay });
        await WritePreferencesResponseAsync(updated);
        return 0;
    }
    if (messageType == "preferences-get")
    {
        await WritePreferencesResponseAsync(PlaybackPreferencesStore.LoadOrDefault());
        return 0;
    }
    if (messageType == "preferences-save")
    {
        var rememberChoices = document.RootElement.TryGetProperty("rememberChoices", out var rememberProperty) &&
            rememberProperty.ValueKind == System.Text.Json.JsonValueKind.True;
        var preferences = PlaybackPreferencesStore.Update(current =>
        {
            if (!rememberChoices) return current with { RememberChoices = false };
            var savedStartMode = document.RootElement.TryGetProperty("startMode", out var savedStartProperty)
                ? savedStartProperty.GetString()
                : null;
            var itemType = document.RootElement.TryGetProperty("itemType", out var itemTypeProperty)
                ? itemTypeProperty.GetString()
                : null;
            var savedScope = document.RootElement.TryGetProperty("scope", out var savedScopeProperty)
                ? savedScopeProperty.GetString()
                : null;
            return current.WithChoice(true, savedStartMode, itemType, savedScope);
        });
        await WritePreferencesResponseAsync(preferences);
        return 0;
    }
    if (messageType is not ("play" or "inspect"))
    {
        await WriteNativeResponseAsync(new { accepted = false, errorCode = "unsupported_request", error = "Type de message navigateur inconnu." });
        return 1;
    }
    if (!document.RootElement.TryGetProperty("itemId", out var itemProperty))
        throw new InvalidDataException("itemId absent du message navigateur.");
    var itemId = ValidateItemId(itemProperty.GetString());
    var scopeText = document.RootElement.TryGetProperty("scope", out var scopeProperty)
        ? scopeProperty.GetString()
        : null;
    var scope = PlaybackQueueResolver.ParseScope(scopeText);

    if (messageType == "inspect")
        return await InspectPlaybackAsync(itemId, scope);

    var startMode = document.RootElement.TryGetProperty("startMode", out var startProperty)
        ? startProperty.GetString()
        : null;
    ParseStartMode(startMode);
    var selectedMediaSourceId = document.RootElement.TryGetProperty("mediaSourceId", out var sourceProperty)
        ? ValidateOptionalIdentifier(sourceProperty.GetString(), "version de média")
        : null;

    // Keep stdout reserved for the framed response, including while resolving
    // the queue. Acknowledge only once VLC has actually been started.
    Console.SetOut(Console.Error);
    var playArguments = new List<string>
    {
        "--item", itemId,
        "--scope", ScopeValue(scope),
        "--start", startMode ?? "resume"
    };
    if (!string.IsNullOrWhiteSpace(selectedMediaSourceId))
        playArguments.AddRange(["--media-source", selectedMediaSourceId]);
    return await PlayAsync([.. playArguments], onStarted);
}

static Task WritePreferencesResponseAsync(PlaybackPreferences preferences) => WriteNativeResponseAsync(new
{
    accepted = true,
    type = "preferences",
    quickPlay = preferences.QuickPlay,
    rememberChoices = preferences.RememberChoices,
    startMode = preferences.StartMode,
    scopes = preferences.Scopes
});

static async Task WriteNativeResponseAsync(object value)
{
    var response = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(value);
    var output = Console.OpenStandardOutput();
    await output.WriteAsync(BitConverter.GetBytes(response.Length));
    await output.WriteAsync(response);
    await output.FlushAsync();
}

static async Task ReadExactlyAsync(Stream stream, byte[] buffer)
{
    var offset = 0;
    while (offset < buffer.Length)
    {
        var read = await stream.ReadAsync(buffer.AsMemory(offset));
        if (read == 0) throw new EndOfStreamException("Le navigateur a fermé la communication.");
        offset += read;
    }
}

static async Task<int> DoctorAsync()
{
    var status = await BridgeDiagnostics.CheckAsync();
    Console.WriteLine($"Version : {status.Version}");
    Console.WriteLine($"Configuration : {(status.Configured ? "OK" : "ABSENTE")} ({status.ConfigPath})");
    Console.WriteLine($"Jellyfin : {(status.JellyfinConnected ? "OK" : "ERREUR")} - {status.JellyfinMessage}");
    Console.WriteLine($"VLC : {(status.VlcReady ? "OK" : "ABSENT")} - {status.VlcPath ?? "non détecté"}");
    Console.WriteLine($"Version VLC : {status.VlcVersion ?? "inconnue"}");
    Console.WriteLine($"Secret : {(status.SecretReady ? "OK" : "ABSENT")}");
    Console.WriteLine($"Chrome : {(status.NativeMessagingReady ? "OK" : "A REPARER")}");
    Console.WriteLine($"Extension : {(status.ExtensionActive ? $"ACTIVE ({status.ExtensionVersion})" : "INACTIVE OU SANS CONTACT")}");
    Console.WriteLine($"Mode : {status.PlaybackMode}");
    Console.WriteLine($"Journal : {status.LogPath}");
    foreach (var finding in status.Findings)
    {
        Console.WriteLine($"[{finding.Severity.ToUpperInvariant()}] {finding.Code} - {finding.Message}");
        Console.WriteLine($"  Action : {finding.Action}");
    }
    return status.Ready ? 0 : 1;
}

static async Task<int> TestPlaybackAsync(string[] args)
{
    if (!args.Contains("--json")) throw new ArgumentException("Utilisez playback-test --json.");
    var check = await PlaybackCheck.RunAsync(args.Contains("--headless"));
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
    {
        passed = check.Passed, code = check.Code, decodedFrames = check.DecodedFrames
    }));
    return 0; // A diagnostic finding is a valid response for the desktop client.
}

static async Task<int> StatusAsync(string[] args)
{
    if (!args.Contains("--json")) throw new ArgumentException("Utilisez status --json.");
    var status = await BridgeDiagnostics.CheckAsync();
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(status,
        new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase }));
    return 0;
}

static async Task<int> SupportBundleAsync(string[] args)
{
    var output = Required(args, "--output");
    var result = await BridgeSupportBundle.CreateAsync(output);
    if (args.Contains("--json"))
    {
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result,
            new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
            }));
    }
    else Console.WriteLine($"Paquet d’assistance créé : {result.Path}");
    return 0;
}

static int Repair()
{
    InstallProtocol();
    InstallNativeHost();
    Console.WriteLine("Intégration navigateur réparée.");
    return 0;
}

static int ShowVersion()
{
    Console.WriteLine($"Jellyfin VLC Bridge {BridgeVersion.Current}");
    return 0;
}

static int Help()
{
    Console.WriteLine("""
Jellyfin VLC Bridge
  version                       Affiche la version installée
  setup                         Configuration Quick Connect recommandée
  setup-api                     Ancienne configuration par clé API
  configure --server URL --user-id ID [--vlc CHEMIN] [--mode http|smb] [--map SERVEUR=CLIENT]
  install-protocol
  install-native-host            Supprime la confirmation répétée du navigateur
  open-extension                Ouvre la fiche officielle Chrome Web Store
  open-help                     Ouvre l'assistance GitHub officielle
  check-update --json           Vérifie la dernière Release GitHub officielle
  download-update --json        Télécharge le nouvel installateur officiel
  playback-test --json          Vérifie Jellyfin et décode la vidéo intégrée avec VLC
  status --json                 État complet lisible par le centre de contrôle
  support-bundle --output ZIP [--json]
                                Crée un paquet d’assistance expurgé
  repair                        Répare le protocole et la connexion Chrome/Edge
  uninstall-cleanup [--purge]    Nettoyage Windows utilisé par le désinstallateur
  play --item ID [--scope auto|single|following|all] [--start resume|restart] [--media-source ID] [--dry-run]
  doctor
""");
    return 2;
}

static string Required(string[] args, string name) => Optional(args, name)
    ?? throw new ArgumentException($"Option requise : {name}");
static string? Optional(string[] args, string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}
static bool ParseStartMode(string? value) => value?.Trim().ToLowerInvariant() switch
{
    null or "" or "resume" => false,
    "restart" => true,
    _ => throw new ArgumentException("Mode de démarrage inconnu.", nameof(value))
};
static string ScopeValue(PlaybackScope scope) => scope switch
{
    PlaybackScope.Single => "single",
    PlaybackScope.Following => "following",
    PlaybackScope.All => "all",
    _ => "auto"
};
static IEnumerable<string> Values(string[] args, string name)
{
    for (var i = 0; i < args.Length - 1; i++) if (args[i] == name) yield return args[i + 1];
}
static PathMapping ParseMapping(string value)
{
    var index = value.IndexOf('=');
    if (index < 1) throw new ArgumentException("Mapping attendu : CHEMIN_SERVEUR=CHEMIN_CLIENT");
    return new PathMapping(value[..index], value[(index + 1)..]);
}
static string ValidateItemId(string? value)
{
    var itemId = value?.Trim();
    if (string.IsNullOrWhiteSpace(itemId) || itemId.Length > 256 || itemId.Any(char.IsControl))
        throw new InvalidDataException("Identifiant de média Jellyfin invalide.");
    return itemId;
}
static string? ValidateOptionalIdentifier(string? value, string label)
{
    if (string.IsNullOrWhiteSpace(value)) return null;
    var identifier = value.Trim();
    if (identifier.Length > 256 || identifier.Any(char.IsControl))
        throw new InvalidDataException($"Identifiant de {label} invalide.");
    return identifier;
}
static Dictionary<string, string> ParseQuery(string query) => query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
    .Select(part => part.Split('=', 2)).ToDictionary(x => Uri.UnescapeDataString(x[0]), x => x.Length > 1 ? Uri.UnescapeDataString(x[1]) : "");
static string ReadSecret()
{
    var result = new System.Text.StringBuilder();
    if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
    while (true)
    {
        var key = Console.ReadKey(true);
        if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return result.ToString(); }
        if (key.Key == ConsoleKey.Backspace && result.Length > 0) result.Length--;
        else if (!char.IsControl(key.KeyChar)) result.Append(key.KeyChar);
    }
}

sealed record PlaybackRunResult(bool CompletedNaturally, long PositionTicks, long DurationTicks);
sealed record PlaybackMedia(ItemInfo Item, string? MediaSourceId, string Media, TimeSpan? ResumeAt);
