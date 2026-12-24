(() => {
  'use strict';

  const fallbackMessages = Object.freeze({
    quickPlayLabel: "One-click playback",
    quickPlayHint: "Shift + click for options. You still choose between versions.",
    quickPlayReady: "Click Play with VLC to use your saved choices. Hold Shift to review them.",
    quickSaveFailed: "Could not save this setting. Check the Bridge and try again.",
    playOptionsHint: "Play with VLC · Shift + click for options",
    testPlayback: "Test playback",
    testHint: "Checks Jellyfin and plays a silent 6-second sample in VLC. No viewing history.",
    testProgress: "Checking Jellyfin and VLC…",
    testSuccess: "Jellyfin connected. VLC decoded the test video through the local relay.",
    serverTimeout: "Jellyfin took too long to reply. Check the connection, then retry.",
    serverResponse: "Unexpected Jellyfin response. Check the server address in the Bridge.",
    vlcExited: "VLC closed before playback started. Run Test playback in the extension and check that Jellyfin can play this version.",
    vlcControlFailed: "VLC did not report playback. Check the VLC installation, then retry.",
    relayFailed: "The local relay could not start. Close the Bridge and try again.",
    decodeFailed: "Decoding was not confirmed. Let the test play to the end and check VLC.",
    shareMissing: "Check folder mappings in Playback settings or switch to HTTP.",
    sourceChanged: "The chosen version is no longer available. Open options again to choose a version.",
    testUnable: "Playback test failed",
    testPassed: "Playback confirmed",
    extensionName: 'Jellyfin VLC Bridge',
    checking: 'Checking…',
    opening: 'Opening…',
    vlcStarted: 'VLC started',
    reloadJellyfin: 'Reload Jellyfin',
    applicationNotInstalled: 'Application not found',
    checkConnection: 'Check the connection',
    checkConnectionTitle: 'Retry the connection to Jellyfin VLC Bridge',
    playWithVlc: 'Play with VLC',
    checkingBridgeTitle: 'Checking Jellyfin VLC Bridge',
    openingMediaTitle: 'Opening the media in VLC',
    playbackStartedTitle: 'Playback started in VLC',
    reloadRequiredTitle: 'The extension was updated: reload this page',
    downloadApplicationTitle: 'Download the Jellyfin VLC Bridge application',
    playOriginalTitle: 'Play the original file with VLC',
    durationMinutes: '$1 min',
    durationHours: '$1 h',
    durationHoursMinutes: '$1 h $2 min',
    scopeEpisodeFollowing: 'This episode and the following ones',
    scopeEpisodeSingle: 'This episode only',
    scopeSeriesFollowing: 'From the next episode',
    scopeSeriesAll: 'The whole series from the beginning',
    scopeSeasonFollowing: 'From the next episode',
    scopeSeasonAll: 'The whole season from the beginning',
    scopeBoxSetFollowing: 'From the next movie',
    scopeBoxSetAll: 'The whole collection from the beginning',
    scopeSingle: 'This media only',
    extensionUpdatedToast: 'The extension was updated. Reload the Jellyfin page.',
    previewUnavailable: 'Preview unavailable',
    retry: 'Retry',
    jellyfinAuthenticationRequired: 'Jellyfin refused the connection. Reconnect your account in the Jellyfin VLC Bridge Control Center, then retry.',
    jellyfinAccessDenied: 'Jellyfin denied access to this media. Check the account permissions in Jellyfin, then retry.',
    jellyfinItemNotFound: 'This media is no longer available in Jellyfin. Refresh the media page and try again.',
    bridgeCommunicationFailed: 'Communication with Jellyfin VLC Bridge failed. Open its Control Center to check the connection, then retry.',
    playbackRequestFailed: 'The media could not be prepared. Check the Jellyfin connection and diagnostics in the Bridge Control Center, then retry.',
    legacyPreviewUnavailable: 'This older Bridge version has no preview. You can launch VLC with the usual settings or update the application.',
    preparePlayback: 'Prepare playback',
    close: 'Close',
    loadingPlaylist: 'Loading playlist…',
    startingPoint: 'Starting point',
    resume: 'Resume',
    playFromBeginning: 'Play from the beginning',
    itemsToPlay: 'Items to play',
    rememberChoices: 'Remember these choices',
    rememberChoicesHint: 'They will be suggested automatically for this type of content.',
    cancel: 'Cancel',
    launchInVlc: 'Launch in VLC',
    itemReady: '1 item ready',
    itemsReady: '$1 items ready',
    noPlayableMedia: 'No playable media in this selection.',
    resumeAt: 'Resume at $1',
    noResume: 'No saved resume point',
    mediaSummary: '$1 media',
    mediasSummary: '$1 media',
    approximatelyDuration: ' • approximately $1',
    andOthers: '… and $1 more',
    launchMediaCount: 'Launch $1 media',
    refreshingPlaylist: 'Refreshing the playlist…',
    classicLaunchWarning: 'Preview unavailable: launching with the usual settings.',
    updateBridgeWarning: 'Update the Bridge to enable preview. Standard playback started.',
    installBridgeToast: 'Install Jellyfin VLC Bridge to use VLC.',
    playbackStartedToast: 'Playback started in VLC.',
    popupExtensionVersion: 'Extension $1',
    popupCheckingTitle: 'Checking the application…',
    popupCheckingDetail: 'Communicating with the Bridge installed on this PC.',
    popupDownload: 'Download the Windows application',
    popupWebsite: 'Help',
    popupGithub: 'GitHub',
    popupSupport: 'Report an issue',
    popupReadyTitle: 'Application connected',
    guideTitle: "First playback",
    guideOne: "Install VLC and the Windows Bridge.",
    guideTwo: "Connect Jellyfin in the Bridge using Quick Connect.",
    guideThree: "Reload Jellyfin in Chrome. Choose Play with VLC, then Launch in VLC.",
    popupReadyDetail: "Open a movie or episode in Jellyfin. Select Play with VLC, then Launch in VLC.",
    popupNotChecked: "Not checked",
    popupOK: "Ready",
    popupNotFound: "Not found",
    popupConnect: "Connect account",
    popupCheck: "Check connection",
    popupOffline: "Unreachable",
    popupRetest: "Test connection",
    popupAllReady: "Ready to play",
    popupOlder: "Update Bridge for detailed checks.",
    popupQuickConnect: "Connect your account with Quick Connect in the Bridge Control Center.",
    popupServerHelp: "Check the server address and network in the Bridge Control Center.",
    popupPlayerHelp: "Install VLC or select vlc.exe in the Bridge settings.",
    popupMissingTitle: 'Application not found',
    popupMissingDetail: 'Install the Windows Bridge. If it is already installed, open its Control Center and repair the browser connection, then retry.'
  });

  function replacePlaceholders(message, substitutions) {
    const values = Array.isArray(substitutions) ? substitutions : [substitutions];
    return values.reduce(
      (result, value, index) => result.replaceAll(`$${index + 1}`, String(value ?? '')),
      message
    );
  }

  function t(key, substitutions) {
    try {
      const translated = globalThis.chrome?.i18n?.getMessage?.(key, substitutions);
      if (translated) return translated;
    } catch { }
    return replacePlaceholders(fallbackMessages[key] || key, substitutions);
  }

  function locale() {
    try {
      return globalThis.chrome?.i18n?.getUILanguage?.() || 'en';
    } catch {
      return 'en';
    }
  }

  const api = Object.freeze({ t, locale });
  globalThis.JellyfinVlcBridgeI18n = api;
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
})();
