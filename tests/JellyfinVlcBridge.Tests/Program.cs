using JellyfinVlcBridge.Core;

if (args.FirstOrDefault() == "--no-one-instance")
{
    if (args.Contains("test-early-exit")) return 1;
    if (!args.Any(arg => arg.StartsWith("--http-port=", StringComparison.Ordinal)))
        return await CliPlaybackRegressionTests.RunUntrackedFakeAsync(args);
    if (CliPlaybackRegressionTests.IsSingleTest(args)) return await CliPlaybackRegressionTests.RunSingleFakeAsync(args);
    return await CliPlaylistIntegrationTests.RunFakeVlcAsync(args);
}

if (args is ["--sample-vlc", var executable])
{
    var sample = await PlaybackCheck.DecodeAsync(executable, headless: true);
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(sample));
    return sample.Passed && sample.DecodedFrames > 0 ? 0 : 1;
}

var tests = new (string Name, Func<Task> Run)[]
{
    ("Vidéo de test intégrée et relais local avec plages HTTP", PlaybackCheckTests.SampleAsync),
    ("Diagnostic de lecture et préférences des anciennes versions", PlaybackCheckTests.FailuresAsync),
    ("Réponses Jellyfin simulées, reprise, versions et séries", PlaybackCheckTests.ResponsesAsync),
    ("Versions de Jellyfin et VLC, contrôle facultatif sans identifiants", BridgeDiagnosticsTests.VersionAsync),
    ("Une configuration échouée préserve la connexion précédente", ConnectionSettingsTests.RunAsync),
    ("Une connexion Jellyfin révoquée propose une nouvelle authentification", BridgeDiagnosticsTests.RunAsync),
    ("La synchronisation désactivée est respectée pour film et playlist", CliPlaybackRegressionTests.WithoutSyncAsync),
    ("VLC fermé trop tôt ne déclenche pas de faux succès", CliPlaybackRegressionTests.EarlyExitAsync),
    ("Un état VLC arrêté ne remet pas la reprise d’un film à zéro", CliPlaybackRegressionTests.SingleStoppedPositionAsync),
    ("Mapping Windows vers SMB", () => Completed(() => Equal(@"\\serveur\Films\Alien\Alien.mkv",
        PathMapper.Map(@"D:\Films\Alien\Alien.mkv", [new(@"D:\Films", @"\\serveur\Films")])))),
    ("Mapping le plus spécifique", () => Completed(() => Equal(@"\\nas\4K\Film.mkv",
        PathMapper.Map(@"D:\Films\4K\Film.mkv", [new(@"D:\Films", @"\\nas\Films"), new(@"D:\Films\4K", @"\\nas\4K")])))),
    ("Un dossier voisin ne correspond pas au mapping SMB", () => Completed(() =>
        Throws<InvalidOperationException>(() => PathMapper.Map(
            @"D:\Films-Archives\Film.mkv", [new(@"D:\Films", @"\\nas\Films")])))),
    ("Échec sans mapping", () => Completed(() => Throws<InvalidOperationException>(() => PathMapper.Map(@"E:\Autre\x.mkv", [])))),
    ("Adresse Jellyfin normalisée", () => Completed(() =>
        Equal("http://192.168.1.25:8096/jellyfin", ServerAddress.Normalize(" http://192.168.1.25:8096/jellyfin/ ")))),
    ("Adresse Jellyfin dangereuse refusée", () => Completed(() =>
        Throws<ArgumentException>(() => ServerAddress.Normalize("file:///C:/films")))),
    ("Configuration enregistrée atomiquement", () => Completed(() =>
    {
        var directory = Path.Combine(Path.GetTempPath(), "JvbConfigTest-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "config.json");
        try
        {
            new BridgeConfig
            {
                ServerUrl = "http://jellyfin:8096/",
                UserId = " user ",
                PlaybackMode = "HTTP"
            }.Save(path);
            var loaded = BridgeConfig.Load(path);
            Equal("http://jellyfin:8096", loaded.ServerUrl);
            Equal("user", loaded.UserId);
            Equal("http", loaded.PlaybackMode);
            Equal(0, Directory.GetFiles(directory, "*.tmp-*").Length);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    })),
    ("Clé de secret stable", () => Completed(() => Equal("JellyfinVlcBridge:192.168.1.25:8096", SecretKeys.ForServer("http://192.168.1.25:8096")))),
    ("Une correspondance SMB nulle est rejetée comme configuration invalide", () => Completed(() =>
        Throws<InvalidDataException>(() => new BridgeConfig
        {
            ServerUrl = "http://jellyfin",
            UserId = "user",
            PlaybackMode = "smb",
            PathMappings = [null!]
        }.Validate()))),
    ("Choix de langue explicite", () => Completed(() =>
    {
        Equal("fr", UiLanguage.GetEffectiveLanguage("fr"));
        Equal("en", UiLanguage.GetEffectiveLanguage("en"));
        Equal("es", UiLanguage.GetEffectiveLanguage("es"));
        Equal("Probar", UiLanguage.Text("Test", "Tester", "Probar", "es"));
        var original = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            foreach (var culture in new[] { "es-ES", "es-MX", "es-AR", "fr-CA", "de-DE" })
            {
                System.Globalization.CultureInfo.CurrentUICulture = new(culture);
                var expected = culture.StartsWith("es") ? "es" : culture == "fr-CA" ? "fr" : "en";
                Equal(expected, UiLanguage.GetEffectiveLanguage("auto"));
                Equal(expected, UiLanguage.GetEffectiveLanguage("invalid"));
                Equal("es", UiLanguage.GetEffectiveLanguage("es"));
                Equal("fr", UiLanguage.GetEffectiveLanguage("fr"));
                Equal("en", UiLanguage.GetEffectiveLanguage("en"));
            }
        }
        finally { System.Globalization.CultureInfo.CurrentUICulture = original; }
    })),
    ("Version de média Jellyfin sélectionnée explicitement", () => Completed(() =>
    {
        var item = new ItemInfo(
            "film", "Film", null,
            [
                new MediaSourceInfo("source-1080", @"D:\Films\Film-1080.mkv", "1080p"),
                new MediaSourceInfo("source-4k", @"D:\Films\Film-4K.mkv", "4K")
            ],
            null);
        Equal("source-4k", MediaSourceSelector.Select(item, "source-4k")?.Id);
        Equal(@"D:\Films\Film-4K.mkv", MediaSourceSelector.Select(item, "source-4k")?.Path);
    })),
    ("Version de média disparue refusée", () => Completed(() =>
    {
        var item = new ItemInfo(
            "film", "Film", null,
            [new MediaSourceInfo("source-1080", @"D:\Films\Film.mkv", "1080p")],
            null);
        Throws<InvalidDataException>(() => MediaSourceSelector.Select(item, "source-absente"));
    })),
    ("Libellé technique de version de média", () => Completed(() =>
    {
        var source = new MediaSourceInfo(
            "source-4k", null, null, "mkv",
            [new MediaStreamInfo("Video", "hevc", 2160)]);
        Equal("4K · HEVC · MKV", MediaSourceSelector.Label(source, 0));
    })),
    ("Conversion temps VLC", () => Completed(() => Equal(42L * TimeSpan.TicksPerSecond, new VlcStatus("playing", 42, 100, 256).PositionTicks))),
    ("La progression suit l’identité VLC malgré les sauts et retours", VlcPlaylistTests.RunAsync),
    ("Le suivi CLI associe les rapports au média réellement lu dans VLC", CliPlaylistIntegrationTests.RunAsync),
    ("Le relais HTTP local se ferme proprement", async () =>
    {
        var handler = new ProxyHandler();
        using var upstreamHttp = new HttpClient(handler);
        await using var proxy = new AuthenticatedStreamProxy(upstreamHttp, "http://jellyfin/video", "secret");
        var localUrl = proxy.Start();
        using var localHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        Equal("media", await localHttp.GetStringAsync(localUrl));
        Equal("secret", handler.Token);
    }),
    ("Le relais authentifie aussi les plages HTTP et les requêtes HEAD", async () =>
    {
        var handler = new ProxyHandler();
        using var upstreamHttp = new HttpClient(handler);
        await using var proxy = new AuthenticatedStreamProxy(upstreamHttp, "http://jellyfin/jellyfin/video", "secret");
        var localUrl = proxy.Start();
        var nextUrl = proxy.AddStream("http://jellyfin/jellyfin/next?MediaSourceId=source");
        Equal(false, localUrl.Contains("secret", StringComparison.Ordinal));
        Equal(false, nextUrl.Contains("secret", StringComparison.Ordinal));
        using var localHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        using var rangeRequest = new HttpRequestMessage(HttpMethod.Get, localUrl);
        rangeRequest.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(1, 3);
        using var rangeResponse = await localHttp.SendAsync(rangeRequest);
        Equal(System.Net.HttpStatusCode.PartialContent, rangeResponse.StatusCode);
        Equal("edi", await rangeResponse.Content.ReadAsStringAsync());
        Equal("bytes 1-3/5", rangeResponse.Content.Headers.ContentRange?.ToString());
        using var headRequest = new HttpRequestMessage(HttpMethod.Head, nextUrl);
        using var headResponse = await localHttp.SendAsync(headRequest);
        Equal(System.Net.HttpStatusCode.OK, headResponse.StatusCode);
        Equal(5L, headResponse.Content.Headers.ContentLength);
        Equal("", await headResponse.Content.ReadAsStringAsync());
        Equal("GET,HEAD", string.Join(',', handler.Methods));
        Equal("/jellyfin/video,/jellyfin/next", string.Join(',', handler.Paths));
        Equal("secret", handler.Token);
    }),
    ("Préférences de lecture enregistrées atomiquement", () => Completed(() =>
    {
        var directory = Path.Combine(Path.GetTempPath(), "JvbPreferencesTest-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "playback-preferences.json");
        try
        {
            var preferences = new PlaybackPreferences().WithChoice(true, "restart", "Series", "all");
            PlaybackPreferencesStore.Save(preferences, path);
            var loaded = PlaybackPreferencesStore.Load(path);
            Equal(true, loaded.RememberChoices);
            Equal("restart", loaded.StartMode);
            Equal("all", loaded.Scopes["series"]);
            Equal(0, Directory.GetFiles(directory, "*.tmp-*").Length);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    })),
    ("Préférences de lecture invalides refusées", () => Completed(() =>
        Throws<InvalidDataException>(() => new PlaybackPreferences
        {
            RememberChoices = true,
            StartMode = "inconnu"
        }.Validate()))),
    ("Identifiant Chrome Web Store officiel", () => Completed(() =>
        Equal("hkjbodgdbjhignhlbecchiigcfigpidp", BridgeLinks.ChromeWebStoreExtensionId))),
    ("Origines Chrome limitées aux deux extensions attendues", () => Completed(() =>
        Equal("hkjbodgdbjhignhlbecchiigcfigpidp,hpbbmehpokomkjfnemlbdlalbmckmkld",
            string.Join(',', BridgeLinks.AllowedExtensionIds)))),
    ("Signal récent de l'extension reconnu", () => Completed(() =>
    {
        var state = new ExtensionHeartbeatState(
            BridgeLinks.DevelopmentExtensionId, "1.3.0", DateTimeOffset.UtcNow);
        Equal(true, ExtensionHeartbeat.IsActive(state));
    })),
    ("Signal ancien de l'extension considéré inactif", () => Completed(() =>
    {
        var state = new ExtensionHeartbeatState(
            BridgeLinks.DevelopmentExtensionId, "1.3.0", DateTimeOffset.UtcNow.AddMinutes(-2));
        Equal(false, ExtensionHeartbeat.IsActive(state));
    })),
    ("Signaux simultanes de l'extension enregistres sans fichier abandonne", async () =>
    {
        var directory = Path.Combine(Path.GetTempPath(), "JvbHeartbeatTest-" + Guid.NewGuid().ToString("N"));
        var filePath = Path.Combine(directory, "extension-heartbeat.json");
        try
        {
            Directory.CreateDirectory(directory);
            await Task.WhenAll(Enumerable.Range(0, 24).Select(index => Task.Run(() =>
                ExtensionHeartbeat.Record(filePath, BridgeLinks.ChromeWebStoreExtensionId, "1.3." + index))));
            var state = System.Text.Json.JsonSerializer.Deserialize<ExtensionHeartbeatState>(File.ReadAllText(filePath));
            Equal(BridgeLinks.ChromeWebStoreExtensionId, state?.ExtensionId);
            Equal(0, Directory.GetFiles(directory, "*.tmp-*").Length);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }),
    ("Dépôt GitHub officiel stable", () => Completed(() =>
        Equal("cryser66/jellyfin-vlc-bridge", BridgeLinks.GitHubRepository))),
    ("Assistance GitHub officielle stable", () => Completed(() =>
        Equal("https://github.com/cryser66/jellyfin-vlc-bridge/issues/new/choose", BridgeLinks.GitHubIssuesUrl))),
    ("Une nouvelle Release GitHub est détectée", async () =>
    {
        using var http = new HttpClient(new ReleaseHandler(false));
        var update = await new GitHubUpdateService(http).CheckAsync();
        Equal(true, update.UpdateAvailable);
        Equal("9.9.9", update.LatestVersion);
        Equal("JellyfinVlcBridge-9.9.9-Setup.exe", update.AssetName);
    }),
    ("Un installateur extérieur à GitHub est refusé", async () =>
    {
        using var http = new HttpClient(new ReleaseHandler(true));
        await ThrowsAsync<InvalidDataException>(() => new GitHubUpdateService(http).CheckAsync());
    }),
    ("Un tag GitHub mal forme est refuse", async () =>
    {
        using var http = new HttpClient(new ReleaseHandler(false, "vv9.9.9"));
        await ThrowsAsync<InvalidDataException>(() => new GitHubUpdateService(http).CheckAsync());
    }),
    ("L'installateur officiel est téléchargé et validé", async () =>
    {
        var directory = Path.Combine(Path.GetTempPath(), "JvbUpdateTest-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var http = new HttpClient(new DownloadReleaseHandler());
            var result = await new GitHubUpdateService(http, _ => true).DownloadLatestAsync(directory);
            Equal("9.9.9", result.Version);
            Equal(true, File.Exists(result.Path));
            Equal(70000L, new FileInfo(result.Path).Length);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }),
    ("Un téléchargement incomplet est supprimé", async () =>
    {
        var directory = Path.Combine(Path.GetTempPath(), "JvbUpdateMismatchTest-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var http = new HttpClient(new DownloadReleaseHandler(70001));
            await ThrowsAsync<InvalidDataException>(() =>
                new GitHubUpdateService(http, _ => true).DownloadLatestAsync(directory));
            Equal(0, Directory.GetFiles(directory, "*.partial-*").Length);
            Equal(0, Directory.GetFiles(directory, "*.exe").Length);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }),
    ("Une empreinte de mise a jour incorrecte est refusee", async () =>
    {
        var directory = Path.Combine(Path.GetTempPath(), "JvbUpdateDigestTest-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var http = new HttpClient(new DownloadReleaseHandler(invalidDigest: true));
            await ThrowsAsync<InvalidDataException>(() =>
                new GitHubUpdateService(http, _ => true).DownloadLatestAsync(directory));
            Equal(0, Directory.GetFiles(directory, "*.partial-*").Length);
            Equal(0, Directory.GetFiles(directory, "*.exe").Length);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }),
    ("Toutes les API protégées utilisent l'authentification commune à Jellyfin 10.x et 12", async () =>
    {
        var handler = new JellyfinAuthorizationHandler("device");
        using var http = new HttpClient(handler);
        var client = new JellyfinClient(http, "http://jellyfin/jellyfin/", "secret", "device");
        Equal("user", (await client.GetUsersAsync()).Single().Id);
        Equal("user", (await client.GetCurrentUserAsync()).Id);
        Equal("item", (await client.GetItemAsync("user", "item")).Id);
        Equal("episode", (await client.GetEpisodesAsync("user", "series", "season")).Single().Id);
        Equal("episode", (await client.GetNextUpEpisodeAsync("user", "series"))?.Id);
        Equal("episode", (await client.GetCollectionItemsAsync("user", "collection")).Single().Id);
        await client.ReportPlaybackStartedAsync("item", "source", "session", 0);
        await client.ReportPlaybackProgressAsync("item", "source", "session", 123, false, 50);
        await client.ReportPlaybackStoppedAsync("item", "source", "session", 456, false);
        Equal(9, handler.RequestCount);
    }),
    ("L'authentification sans identifiant d'appareil reste valide", async () =>
    {
        var handler = new JellyfinAuthorizationHandler(null);
        using var http = new HttpClient(handler);
        var client = new JellyfinClient(http, "http://jellyfin/jellyfin", "secret");
        Equal("user", (await client.GetCurrentUserAsync()).Id);
        Equal("user", (await client.GetUsersAsync()).Single().Id);
        Equal(2, handler.RequestCount);
    }),
    ("Les valeurs spéciales d'identification sont encodées dans l'en-tête", async () =>
    {
        const string specialDevice = "PC \"Salon\",+é\r\nDevice: test";
        var handler = new JellyfinAuthorizationHandler(specialDevice);
        using var http = new HttpClient(handler);
        var client = new JellyfinClient(http, "http://jellyfin/jellyfin", "secret", specialDevice);
        Equal("user", (await client.GetCurrentUserAsync()).Id);
    }),
    ("Quick Connect utilise POST et transmet uniquement l'identité du client", async () =>
    {
        var handler = new QuickConnectHandler();
        using var http = new HttpClient(handler);
        var client = new JellyfinClient(http, "http://jellyfin/jellyfin/", "unused-token", "unused-device");
        Equal("123456", (await client.InitiateQuickConnectAsync("quick-device")).Code);
        Equal(true, (await client.GetQuickConnectStateAsync("quick-device", "quick-secret")).Authenticated);
        Equal("new-token", (await client.AuthenticateWithQuickConnectAsync("quick-device", "quick-secret")).AccessToken);
        Equal("POST,GET,POST", string.Join(',', handler.Methods));
    }),
    ("Les appels Jellyfin ont un délai maximal", async () =>
    {
        using var http = new HttpClient(new HangingHandler()) { Timeout = Timeout.InfiniteTimeSpan };
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device", TimeSpan.FromMilliseconds(75));
        await ThrowsAsync<OperationCanceledException>(() => client.GetCurrentUserAsync());
    }),
    ("Fin naturelle déclenche l'épisode suivant", () => Completed(() =>
        Equal(true, PlaybackQueueResolver.ShouldContinue(TimeSpan.FromMinutes(42).Ticks, TimeSpan.FromMinutes(43).Ticks, false)))),
    ("Fermeture manuelle arrête la série", () => Completed(() =>
        Equal(false, PlaybackQueueResolver.ShouldContinue(TimeSpan.FromMinutes(12).Ticks, TimeSpan.FromMinutes(43).Ticks, false)))),
    ("Une série commence au prochain épisode Jellyfin", async () =>
    {
        using var http = new HttpClient(new SeriesQueueHandler());
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device");
        var series = new ItemInfo("series", "Ma série", null, null, null, Type: "Series");
        var queue = await PlaybackQueueResolver.ResolveAsync(client, "user", series);
        Equal(2, queue.Count);
        Equal("episode-2", queue[0].Id);
        Equal("episode-3", queue[1].Id);
    }),
    ("Une série peut être limitée au prochain épisode", async () =>
    {
        using var http = new HttpClient(new SeriesQueueHandler());
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device");
        var series = new ItemInfo("series", "Ma série", null, null, null, Type: "Series");
        var queue = await PlaybackQueueResolver.ResolveAsync(client, "user", series, PlaybackScope.Single);
        Equal(1, queue.Count);
        Equal("episode-2", queue[0].Id);
    }),
    ("Une série complète commence au premier épisode", async () =>
    {
        using var http = new HttpClient(new SeriesQueueHandler());
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device");
        var series = new ItemInfo("series", "Ma série", null, null, null, Type: "Series");
        var queue = await PlaybackQueueResolver.ResolveAsync(client, "user", series, PlaybackScope.All);
        Equal(3, queue.Count);
        Equal("episode-1", queue[0].Id);
    }),
    ("Les étendues de lecture sont validées", () => Completed(() =>
    {
        Equal(PlaybackScope.Automatic, PlaybackQueueResolver.ParseScope(null));
        Equal(PlaybackScope.Following, PlaybackQueueResolver.ParseScope("following"));
        Equal(PlaybackScope.All, PlaybackQueueResolver.ParseScope("all"));
        Throws<ArgumentException>(() => PlaybackQueueResolver.ParseScope("inconnue"));
    })),
    ("Un épisode seul ne charge pas le reste de la série", async () =>
    {
        using var http = new HttpClient(new NoRequestHandler());
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device");
        var episode = new ItemInfo(
            "episode-2", "Deux", @"D:\Series\S01E02.mkv", null, null,
            Type: "Episode", SeriesId: "series", SeasonId: "season-1");
        var queue = await PlaybackQueueResolver.ResolveAsync(client, "user", episode, PlaybackScope.Single);
        Equal(1, queue.Count);
        Equal("episode-2", queue[0].Id);
    }),
    ("Une collection devient une liste de films", async () =>
    {
        var handler = new CollectionQueueHandler();
        using var http = new HttpClient(handler);
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device");
        var collection = new ItemInfo("pirates", "Pirates des Caraïbes", null, null, null, Type: "BoxSet");
        var queue = await PlaybackQueueResolver.ResolveAsync(client, "user", collection);
        Equal(2, queue.Count);
        Equal("movie-2", queue[0].Id);
        Equal("movie-3", queue[1].Id);
        Equal(true, handler.ValidQuery);
    }),
    ("Un épisode absent de la liste reste celui qui a été choisi", async () =>
    {
        using var http = new HttpClient(new SeriesQueueHandler());
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device");
        var selected = new ItemInfo(
            "episode-absent", "Épisode choisi", @"D:\Series\Special.mkv", null, null,
            Type: "Episode", SeriesId: "series");
        foreach (var scope in new[] { PlaybackScope.Automatic, PlaybackScope.Following })
        {
            var queue = await PlaybackQueueResolver.ResolveAsync(client, "user", selected, scope);
            Equal(1, queue.Count);
            Equal("episode-absent", queue[0].Id);
        }
    }),
    ("Un épisode choisi démarre la suite même s'il a déjà été vu", async () =>
    {
        using var http = new HttpClient(new SeriesQueueHandler());
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device");
        var selected = new ItemInfo(
            "episode-1", "Un", @"D:\Series\S01E01.mkv", null, new UserItemData(0, true),
            Type: "Episode", SeriesId: "series");
        var queue = await PlaybackQueueResolver.ResolveAsync(client, "user", selected, PlaybackScope.Following);
        Equal("episode-1,episode-2,episode-3", string.Join(',', queue.Select(item => item.Id)));
    }),
    ("Une collection complète reprend au premier film", async () =>
    {
        using var http = new HttpClient(new CollectionQueueHandler());
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device");
        var collection = new ItemInfo("pirates", "Pirates des Caraïbes", null, null, null, Type: "BoxSet");
        var queue = await PlaybackQueueResolver.ResolveAsync(client, "user", collection, PlaybackScope.All);
        Equal(3, queue.Count);
        Equal("movie-1", queue[0].Id);
    }),
    ("Le paquet d'assistance retire les données privées", () => Completed(() =>
    {
        const string token = "token-tres-secret-123456";
        var config = new BridgeConfig
        {
            ServerUrl = "http://192.168.1.90:8096",
            UserId = "956b5d10c0fba3ca8dfa4c0777302559"
        };
        var source = $"""
        server={config.ServerUrl}
        user={config.UserId}
        token={token}
        Authorization: Bearer {token}
        stream?api_key={token}
        media="D:\Films privés\Vacances.mkv"
        share=\\PC-PRIVE\Films\Vacances.mkv
        """;
        var sanitized = BridgeSupportBundle.Sanitize(source, config, token);
        Equal(false, sanitized.Contains(config.ServerUrl, StringComparison.OrdinalIgnoreCase));
        Equal(false, sanitized.Contains(config.UserId, StringComparison.OrdinalIgnoreCase));
        Equal(false, sanitized.Contains(token, StringComparison.OrdinalIgnoreCase));
        Equal(false, sanitized.Contains(@"D:\Films privés", StringComparison.OrdinalIgnoreCase));
        Equal(false, sanitized.Contains(@"\\PC-PRIVE\Films", StringComparison.OrdinalIgnoreCase));
        Equal(true, sanitized.Contains("<REDACTED>", StringComparison.Ordinal));
    })),
    ("Le paquet d'assistance retire tout l'en-tête MediaBrowser sans secret enregistré", () => Completed(() =>
    {
        const string source = "Authorization: MediaBrowser Client=\"Bridge\", DeviceId=\"ancien-appareil\", Token=\"ancien-jeton%20secret\"\r\nSuite du diagnostic";
        var sanitized = BridgeSupportBundle.Sanitize(source, null, null);
        Equal(false, sanitized.Contains("ancien-jeton", StringComparison.Ordinal));
        Equal(false, sanitized.Contains("ancien-appareil", StringComparison.Ordinal));
        Equal(true, sanitized.Contains("Authorization: <REDACTED>", StringComparison.Ordinal));
        Equal(true, sanitized.Contains("Suite du diagnostic", StringComparison.Ordinal));
    })),
    ("Rapports Jellyfin", async () =>
    {
        var handler = new CaptureHandler();
        using var http = new HttpClient(handler);
        var client = new JellyfinClient(http, "http://jellyfin", "secret", "device");
        await client.ReportPlaybackStartedAsync("956b5d10-c0fb-a3ca-8dfa-4c0777302559", "source", "session", 123);
        await client.ReportPlaybackProgressAsync("956b5d10-c0fb-a3ca-8dfa-4c0777302559", "source", "session", 456, false, 50);
        await client.ReportPlaybackStoppedAsync("956b5d10-c0fb-a3ca-8dfa-4c0777302559", "source", "session", 789, false);
        Equal("/Sessions/Playing,/Sessions/Playing/Progress,/Sessions/Playing/Stopped", string.Join(',', handler.Paths));
        if (handler.Bodies.Any(x => !x.Contains("\"playSessionId\":\"session\""))) throw new Exception("PlaySessionId absent");
    })
};

var failures = 0;
foreach (var test in tests)
{
    try { await test.Run(); Console.WriteLine($"OK  {test.Name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"KO  {test.Name}: {ex}"); }
}
return failures;

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"attendu={expected}, obtenu={actual}");
}
static void Throws<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception($"exception {typeof(T).Name} attendue");
}
static Task Completed(Action action) { action(); return Task.CompletedTask; }
static async Task ThrowsAsync<T>(Func<Task> action) where T : Exception
{
    try { await action(); }
    catch (T) { return; }
    throw new Exception($"exception {typeof(T).Name} attendue");
}

sealed class CaptureHandler : HttpMessageHandler
{
    public List<string> Paths { get; } = [];
    public List<string> Bodies { get; } = [];
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Paths.Add(request.RequestUri!.AbsolutePath);
        Bodies.Add(request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
        return new HttpResponseMessage(System.Net.HttpStatusCode.NoContent);
    }
}

sealed class NoRequestHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Aucune requête Jellyfin ne devait être envoyée.");
}

sealed class ProxyHandler : HttpMessageHandler
{
    public string? Token { get; private set; }
    public List<string> Methods { get; } = [];
    public List<string> Paths { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Token = AuthorizationAssertions.Read(request)["Token"];
        Methods.Add(request.Method.Method);
        Paths.Add(request.RequestUri!.AbsolutePath);
        var range = request.Headers.Range?.ToString();
        if (range is not null && range != "bytes=1-3")
            throw new Exception("La plage HTTP a été modifiée.");
        var response = new HttpResponseMessage(range is null
            ? System.Net.HttpStatusCode.OK : System.Net.HttpStatusCode.PartialContent)
        {
            Content = new StringContent(range is null ? "media" : "edi", System.Text.Encoding.UTF8, "application/octet-stream")
        };
        if (range is not null)
            response.Content.Headers.ContentRange = new System.Net.Http.Headers.ContentRangeHeaderValue(1, 3, 5);
        return Task.FromResult(response);
    }
}

static class AuthorizationAssertions
{
    public static Dictionary<string, string> Read(HttpRequestMessage request, bool requireToken = true)
    {
        if (request.Headers.Contains("X-Emby-Token") || request.Headers.Contains("X-Emby-Authorization") ||
            request.Headers.Contains("X-MediaBrowser-Token"))
            throw new Exception("Une méthode d'authentification désactivée dans Jellyfin 12 a été envoyée.");
        if (request.RequestUri!.Query.Contains("ApiKey", StringComparison.OrdinalIgnoreCase) ||
            request.RequestUri.Query.Contains("api_key", StringComparison.OrdinalIgnoreCase))
            throw new Exception("Le jeton ne doit pas être ajouté à l'adresse HTTP.");
        var authorization = request.Headers.Authorization;
        if (authorization?.Scheme != "MediaBrowser" || string.IsNullOrEmpty(authorization.Parameter))
            throw new Exception("L'en-tête Authorization MediaBrowser est absent.");
        if (authorization.Parameter.Any(c => c is < ' ' or > '~'))
            throw new Exception("Les valeurs de l'en-tête doivent être encodées.");
        var result = new Dictionary<string, string>();
        foreach (var part in authorization.Parameter.Split(','))
        {
            var pair = part.Trim().Split('=', 2);
            if (pair.Length != 2 || pair[1].Length < 2 || pair[1][0] != '"' || pair[1][^1] != '"')
                throw new Exception("Un paramètre d'authentification n'est pas entre guillemets.");
            result.Add(pair[0], Uri.UnescapeDataString(pair[1][1..^1]));
        }
        if (requireToken && (!result.TryGetValue("Token", out var token) || token != "secret"))
            throw new Exception("Le jeton de test n'est pas dans Authorization.");
        return result;
    }
}

sealed class JellyfinAuthorizationHandler(string? expectedDeviceId) : HttpMessageHandler
{
    public int RequestCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var authorization = AuthorizationAssertions.Read(request);
        if (expectedDeviceId is null)
        {
            if (authorization.Count != 1)
                throw new Exception("L'authentification sans appareil doit préserver l'identité du jeton.");
        }
        else if (authorization.GetValueOrDefault("DeviceId") != expectedDeviceId ||
            authorization.GetValueOrDefault("Client") != "Jellyfin VLC Bridge" ||
            authorization.GetValueOrDefault("Device") != Environment.MachineName ||
            authorization.GetValueOrDefault("Version") != BridgeVersion.Current)
            throw new Exception("L'identité du client Jellyfin est incomplète ou modifiée.");
        var path = request.RequestUri!.AbsolutePath;
        if (!path.StartsWith("/jellyfin/", StringComparison.Ordinal))
            throw new Exception("Le préfixe du serveur Jellyfin a été perdu.");
        RequestCount++;
        if (path.Contains("/Sessions/", StringComparison.Ordinal))
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NoContent));
        var json = path switch
        {
            "/jellyfin/Users" => """[{"Id":"user","Name":"User"}]""",
            "/jellyfin/Users/Me" => """{"Id":"user","Name":"User"}""",
            "/jellyfin/Users/user/Items/item" => """{"Id":"item","Name":"Film","Type":"Movie"}""",
            _ => """{"Items":[{"Id":"episode","Name":"Episode","Type":"Episode"}]}"""
        };
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        });
    }
}

sealed class QuickConnectHandler : HttpMessageHandler
{
    public List<string> Methods { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var authorization = AuthorizationAssertions.Read(request, requireToken: false);
        if (authorization.ContainsKey("Token") || authorization.GetValueOrDefault("DeviceId") != "quick-device")
            throw new Exception("Quick Connect doit utiliser son identité sans jeton enregistré.");
        Methods.Add(request.Method.Method);
        var path = request.RequestUri!.AbsolutePath;
        if (path == "/jellyfin/QuickConnect/Connect" && request.RequestUri.Query != "?secret=quick-secret")
            throw new Exception("Le secret Quick Connect attendu est absent.");
        if (path == "/jellyfin/Users/AuthenticateWithQuickConnect")
        {
            using var body = System.Text.Json.JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            if (body.RootElement.GetProperty("secret").GetString() != "quick-secret")
                throw new Exception("Le secret Quick Connect attendu est absent du corps JSON.");
        }
        var json = path switch
        {
            "/jellyfin/QuickConnect/Initiate" => """{"Code":"123456","Secret":"quick-secret","Authenticated":false}""",
            "/jellyfin/QuickConnect/Connect" => """{"Code":"123456","Secret":"quick-secret","Authenticated":true}""",
            "/jellyfin/Users/AuthenticateWithQuickConnect" => """{"AccessToken":"new-token","User":{"Id":"user","Name":"User"}}""",
            _ => throw new Exception("Route Quick Connect inattendue.")
        };
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
    }
}

sealed class SeriesQueueHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var json = request.RequestUri!.AbsolutePath.EndsWith("/Shows/NextUp", StringComparison.Ordinal)
            ? """{"Items":[{"Id":"episode-2","Name":"Deux","Type":"Episode","Path":"D:\\Series\\S01E02.mkv"}],"TotalRecordCount":1}"""
            : """{"Items":[{"Id":"episode-1","Name":"Un","Type":"Episode","Path":"D:\\Series\\S01E01.mkv","UserData":{"PlaybackPositionTicks":0,"Played":true}},{"Id":"episode-2","Name":"Deux","Type":"Episode","Path":"D:\\Series\\S01E02.mkv","UserData":{"PlaybackPositionTicks":1200000000,"Played":false}},{"Id":"episode-3","Name":"Trois","Type":"Episode","Path":"D:\\Series\\S01E03.mkv","UserData":{"PlaybackPositionTicks":0,"Played":false}}],"TotalRecordCount":3}""";
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        });
    }
}

sealed class CollectionQueueHandler : HttpMessageHandler
{
    public bool ValidQuery { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var query = request.RequestUri!.Query;
        ValidQuery = query.Contains("ParentId=pirates", StringComparison.Ordinal) &&
            query.Contains("Recursive=true", StringComparison.Ordinal) &&
            query.Contains("IncludeItemTypes=Movie,Video", StringComparison.Ordinal) &&
            query.Contains("SortBy=SortName", StringComparison.Ordinal) &&
            query.Contains("EnableUserData=true", StringComparison.Ordinal);
        var json = """
        {
          "Items": [
            {"Id":"movie-1","Name":"La Malédiction du Black Pearl","Type":"Movie","Path":"D:\\Films\\Pirates1.mkv","UserData":{"PlaybackPositionTicks":0,"Played":true}},
            {"Id":"movie-2","Name":"Le Secret du coffre maudit","Type":"Movie","Path":"D:\\Films\\Pirates2.mkv","UserData":{"PlaybackPositionTicks":1200000000,"Played":false}},
            {"Id":"movie-3","Name":"Jusqu'au bout du monde","Type":"Movie","Path":"D:\\Films\\Pirates3.mkv","UserData":{"PlaybackPositionTicks":0,"Played":false}}
          ],
          "TotalRecordCount": 3
        }
        """;
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        });
    }
}

sealed class ReleaseHandler(bool evil, string tag = "v9.9.9") : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var download = evil
            ? "https://example.com/JellyfinVlcBridge-9.9.9-Setup.exe"
            : "https://github.com/cryser66/jellyfin-vlc-bridge/releases/download/v9.9.9/JellyfinVlcBridge-9.9.9-Setup.exe";
        var json = $$"""
        {
          "tag_name": "{{tag}}",
          "html_url": "https://github.com/cryser66/jellyfin-vlc-bridge/releases/tag/v9.9.9",
          "assets": [{
            "name": "JellyfinVlcBridge-9.9.9-Setup.exe",
            "browser_download_url": "{{download}}",
            "size": 200000,
            "digest": "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
          }]
        }
        """;
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        });
    }
}

sealed class DownloadReleaseHandler(long declaredSize = 70000, bool invalidDigest = false) : HttpMessageHandler
{
    private int requestNumber;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        requestNumber++;
        if (requestNumber == 1)
        {
            var expectedDigest = invalidDigest
                ? new string('a', 64)
                : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(new byte[70000])).ToLowerInvariant();
            var json = $$"""
            {
              "tag_name": "v9.9.9",
              "html_url": "https://github.com/cryser66/jellyfin-vlc-bridge/releases/tag/v9.9.9",
              "assets": [{
                "name": "JellyfinVlcBridge-9.9.9-Setup.exe",
                "browser_download_url": "https://github.com/cryser66/jellyfin-vlc-bridge/releases/download/v9.9.9/JellyfinVlcBridge-9.9.9-Setup.exe",
                "size": {{declaredSize}},
                "digest": "sha256:{{expectedDigest}}"
              }]
            }
            """;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
        }

        var installer = new byte[70000];
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(installer)
        });
    }
}

sealed class HangingHandler : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        throw new InvalidOperationException("Ce code ne doit jamais être atteint.");
    }
}
