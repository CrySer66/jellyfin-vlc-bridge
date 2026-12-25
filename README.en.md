<p align="center">
  <img src="browser-extension/icons/icon128.png" width="96" alt="Jellyfin VLC Bridge icon">
</p>

<h1 align="center">Jellyfin VLC Bridge</h1>

<p align="center">Your Jellyfin movies and shows in VLC, from your browser.</p>

<p align="center">
  <a href="https://github.com/CrySer66/jellyfin-vlc-bridge/releases/latest"><strong>1. Download the Windows application</strong></a>
  ·
  <a href="https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp"><strong>2. Add the Chrome extension</strong></a>
</p>

<p align="center">
  <a href="https://cryser66.github.io/jellyfin-vlc-bridge/en/">Official site and interactive demo</a>
  · <a href="https://cryser66.github.io/jellyfin-vlc-bridge/en/#help">Troubleshooting</a>
  · <a href="README.md">Français</a>
  · <a href="https://cryser66.github.io/jellyfin-vlc-bridge/es/">Español</a>
</p>

Jellyfin VLC Bridge adds a **Play with VLC** button to your browser. Choose a movie or show in Jellyfin, then watch it in VLC on your PC. Your progress is saved in Jellyfin.

**You need:** Windows 10 or 11 x64, [VLC](https://www.videolan.org/vlc/), Google Chrome and a Jellyfin server you can access, with Quick Connect enabled.

<p align="center">
  <img src="site/public/assets/bridge-en.png" width="820" alt="Jellyfin VLC Bridge Control Center for Windows">
</p>

[View screenshots of Chrome extension 1.11.0](assets/chrome-web-store/1.11.0/)

## Get started

1. **Install the Windows application.** On the download page above, open the file ending in **`-Setup.exe`** and follow the setup wizard.
2. **Connect Jellyfin.** Enter your server address. The wizard displays a code to approve in **Jellyfin → Settings → Quick Connect**.
3. **Add the Chrome extension and play a video.** Use the second link above, reload Jellyfin, open a movie or episode and select **Play with VLC**. Choose your options, then **Launch in VLC**.

You need both the application and the extension. Installing the Bridge does not require administrator rights. Updates keep your connection and settings.

## When you watch

- Resume where you left off, or start from the beginning.
- Keep your progress and watched episodes in Jellyfin.
- Play the next episodes in a season or movies in a collection.
- Choose a media version, such as 1080p or 4K, when available.

The Windows app and extension support English, French and Spanish. The **Language** menu in the Control Center follows Windows by default. Choose **Español** to switch to Spanish immediately. Select audio and subtitle tracks in VLC.

## Need help?

Open **Jellyfin VLC Bridge** from the Start menu and click **Test playback**. A silent six-second clip helps you check the connection and VLC playback without changing your viewing history.

Read the [installation and troubleshooting guide](INSTALLATION.en.md). If Windows displays SmartScreen, see the [download verification guide](docs/VERIFY_DOWNLOADS.md): the application does not yet have a Windows code signature.

To report a problem, use the [support form](https://github.com/CrySer66/jellyfin-vlc-bridge/issues/new/choose).

## Learn more

- [Jellyfin compatibility](docs/COMPATIBILITY.md) · [Release history](CHANGELOG.md)
- [Privacy](PRIVACY.md) · [Security](SECURITY.md)
- [Development](docs/DEVELOPMENT.md) · [Contributing](CONTRIBUTING.md) · [Distribution](docs/DISTRIBUTION.md)

No advertising or telemetry. This independent project is not affiliated with Jellyfin, VideoLAN, Google or Microsoft, and is distributed under the [MIT license](LICENSE).
