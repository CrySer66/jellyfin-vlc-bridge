# Installation guide

[Documentation française](INSTALLATION.md)

Follow the steps below to install the Windows application, add the Chrome
extension and play your first video. WinGet and automated installation options
are grouped at the end of this guide.

## Requirements

- Windows 10 or Windows 11, x64;
- VLC Media Player;
- Google Chrome;
- a Jellyfin server reachable from the PC;
- Quick Connect enabled in Jellyfin.

The required .NET runtime is included with the application. VLC and the Chrome
extension are the only separate components to install.

## Install the Bridge

1. Download `JellyfinVlcBridge-<version>-Setup.exe` from the
   [latest GitHub Release](https://github.com/CrySer66/jellyfin-vlc-bridge/releases/latest).
2. Run the installer.
3. Enter the Jellyfin server address, for example `http://192.168.1.25:8096`.
4. The installer displays a temporary Quick Connect code.
5. In Jellyfin, open **Settings → Quick Connect**, enter the code and approve it.
6. Wait for the **Installation completed successfully** message.

Starting with version 1.24.1, the Windows app, installer and uninstaller support English, French and Spanish. Choose **Language** in the lower-left corner of the Control Center to switch languages. The Bridge remembers your choice. **Automatic** follows Windows and defaults to English for other languages.

Installing a newer version over an existing installation keeps the Jellyfin
connection and displays the saved server address. To use a different server,
select **Change Jellyfin server** and approve the new Quick Connect code. The
old connection is preserved until the new connection succeeds.

## Install the Chrome extension

After a first installation, select **Open Chrome Web Store** in the setup
wizard. On the extension listing, select **Add to Chrome**, then confirm.

If the wizard is closed or this button is hidden after an update, open the
official listing directly:

[Jellyfin VLC Bridge on the Chrome Web Store](https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp)

Chrome automatically installs extension updates after Google has reviewed them.
Selecting the extension icon checks its connection to the Windows application.
**Application connected** confirms that connection; the Control Center checks
Jellyfin and VLC separately.

If the application cannot be found, use the download offered. For a temporary
connection problem, select **Retry**.

## Test the connection

Open the extension in Chrome, then select **Test connection** in the Control Center. This checks account access, VLC detection and recent contact with Chrome without starting playback. **On standby** means that the extension has responded before but its last contact was over 50 seconds ago. Open it again to confirm the connection.

With Bridge 1.22.0 and extension 1.10.0, Chrome also displays all three results. Older extensions continue to work. Jellyfin and VLC update recommendations use reference versions shipped with the Bridge. Back up the server before updating it.

## Test playback and enable one-click playback

Starting with Windows app version 1.24.0, **Test playback** checks your Jellyfin account and plays a silent six-second video in VLC. Let the clip finish. The Bridge streams the bundled video through the local HTTP relay. The test leaves your Jellyfin viewing history untouched. It does not check individual movie permissions or SMB shares.

Starting with extension 1.12.0, you can also run the test from the Chrome popup. If VLC takes focus, reopen the popup just after the test to see the result.

Enable **One-click playback** in the popup for direct launches. The default is off. **Shift + click** on **Play with VLC** always opens the options. For shows and episodes, first select a playback scope and remember your choices. When several versions are offered you still get to choose. You can turn the option off in the popup at any time.

## First playback

1. Reload the Jellyfin page.
2. Open a movie, episode, season, show or collection.
3. Select **Play with VLC**.
4. Choose whether to resume or restart and, for grouped content, which items to
   include. If several file versions are available, choose the one you want.
5. Select **Launch in VLC**.

The Bridge works silently in the background. Shows and collections are prepared
as VLC playlists so the next item can start in the same VLC window.

## Control Center

Open **Jellyfin VLC Bridge** from the Windows Start menu. It immediately checks
Jellyfin, VLC and the Chrome/Edge integration.

After installation, a Jellyfin VLC Bridge icon starts quietly in the Windows
notification area. **Minimize** keeps the window in the taskbar, while **Close**
hides it near the clock. Double-click the icon to reopen the Control Center; its
menu can also refresh diagnostics or
quit the icon until the next Windows sign-in. Playback from the extension remains
available even when the notification icon has been closed.

- **Repair browser** registers the local communication with the extension again;
- **Settings → Advanced options** selects HTTP Direct Play or SMB and the VLC executable;
- **Copy a diagnostic without secrets** copies useful version and status
  information without a token or user identifier;
- **Create support package** saves a ZIP containing the diagnostic and recent
  redacted logs, ready to attach to a GitHub Issue;
- **Help and report a bug** opens the official guides and support forms.

When a check fails, the corresponding card explains the likely cause and
suggests the next action. Support packages automatically remove tokens, Jellyfin
identifiers, server addresses and personal Windows paths.

## Playback modes

**HTTP Direct Play** is recommended. Jellyfin sends the original media to a local
authenticated relay and VLC reads it without video transcoding.

**SMB** lets VLC open an existing Windows network share directly. Use it only
when that share already works in File Explorer, then configure the server-folder
to client-share mapping in the Control Center.

## Updates

The Control Center checks the latest official Release from
`CrySer66/jellyfin-vlc-bridge`. When an update is available, select **Install**.
The installer replaces the application files while preserving the Quick Connect
token, configuration and playback preferences.

The Chrome extension is updated separately and automatically by the Chrome Web
Store.

### After upgrading to Jellyfin 12

1. Install Bridge **1.18.1 or later** over the existing installation. The connection and settings are preserved.
2. Check the extension version in `chrome://extensions`: **1.8.1 or later** displays preparation errors in the playback dialog. Its Chrome Web Store rollout is independent of the Bridge release.
3. Fully reload existing Jellyfin tabs with **Ctrl+Shift+R**, open a movie or episode, then select **Play with VLC → Launch in VLC**.

If the dialog still reports an authentication failure, open the Control Center and refresh diagnostics. Repeat Quick Connect only if diagnostics ask you to reconnect the server. See the [compatibility guide](docs/COMPATIBILITY.md#jellyfin-10x-and-12) for checks of older and newer versions.

## Quick troubleshooting

### The button does not appear

- confirm that the extension is installed and enabled in `chrome://extensions`;
- fully reload Jellyfin;
- open a media page that has a playback action.

### VLC does not start

- confirm that you selected **Launch in VLC** in the playback dialog;
- open **Jellyfin VLC Bridge** from the Start menu and follow the suggested action: install VLC, connect Jellyfin or check again;
- if the browser connection is incomplete, select **Diagnostics → Repair browser**, then reload Jellyfin.

### Quick Connect does not work

- verify the server address;
- enable Quick Connect in Jellyfin administration;
- confirm that the PC can open Jellyfin in its browser.

### SmartScreen or antivirus warning

The installer does not yet have a Windows code signature. Download it from the
official page and follow the [verification guide](docs/VERIFY_DOWNLOADS.md)
before responding to the warning.

## Uninstall

Open:

```text
Windows Settings → Apps → Installed apps → Jellyfin VLC Bridge
```

The uninstaller offers two choices:

- **Keep the connection** for a future reinstallation;
- **Delete everything** to remove the Jellyfin configuration and token as well.

Chrome manages the extension separately. Remove it from `chrome://extensions`.

## Install with WinGet (optional)

Version 1.18.0 was [accepted into the WinGet community repository on August 31, 2026](https://github.com/microsoft/winget-pkgs/pull/413912). During our check that day, the refreshed catalog did not offer it yet. There is no need to uninstall the Bridge or change your configuration.

In PowerShell or Windows Terminal, check availability first without installing anything:

```powershell
winget source update --name winget
winget show --id CrySer66.JellyfinVlcBridge --exact --source winget
```

If WinGet reports **No package found matching input criteria**, try again later or use the GitHub installer above. If the `winget` command is missing, see the [Microsoft guide](https://learn.microsoft.com/windows/package-manager/winget/) or use the standard installer. Do not disable security checks or reset sources to work around the wait.

Once the listing is available, install the Bridge with:

```powershell
winget install --id CrySer66.JellyfinVlcBridge --exact --source winget --silent
```

This uses the same official installer hosted on GitHub. WinGet verifies its hash, and the manifest declares **VideoLAN.VLC** as a dependency. Installing VLC may require administrator approval; the Bridge itself is installed for the current user. Read any agreement prompts displayed by WinGet.

Silent installation does not open a browser or a connection window. Once it finishes:

1. Open **Jellyfin VLC Bridge** from the Start menu and connect your server using **Quick Connect**.
2. Install the [official Chrome extension](https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp) separately.
3. Reload Jellyfin and try **Play with VLC** on a movie or episode.

For a future update available in WinGet, close the Control Center and finish any active playback, then run:

```powershell
winget upgrade --id CrySer66.JellyfinVlcBridge --exact --source winget --silent
```

Your Quick Connect token and settings are preserved. WinGet versions may arrive after GitHub Releases, so **no available upgrade** is not necessarily an error. The Control Center's built-in updater remains usable; do not run both update methods at the same time.

To uninstall, use **Windows Settings → Apps → Jellyfin VLC Bridge**, as described under [Uninstall](#uninstall). WinGet does not replace Chrome's extension management or an Authenticode signature, and does not guarantee that SmartScreen warnings disappear.

Microsoft references: [installation](https://learn.microsoft.com/windows/package-manager/winget/install), [upgrades](https://learn.microsoft.com/windows/package-manager/winget/upgrade).

## Automated installation (advanced)

The Setup accepts `/quiet` for package managers and unattended deployments:

```powershell
.\JellyfinVlcBridge-<version>-Setup.exe /quiet
```

This mode installs the files and Windows integration without opening Chrome,
the Control Center or Quick Connect. On first use, open **Jellyfin VLC Bridge**
from the Start menu and connect the server through Quick Connect. An existing
connection is preserved during an update.

The `/silent`, `/S`, `--quiet` and `--silent` aliases are also accepted.
Unattended removal uses the Windows `QuietUninstallString` and keeps the
connection by default. The uninstaller script's technical `-Silent -Purge`
option also removes the configuration and token.

## Files and Windows integration

Application:

```text
%LOCALAPPDATA%\JellyfinVlcBridge\App
```

Non-secret configuration:

```text
%LOCALAPPDATA%\JellyfinVlcBridge\config.json
```

The Quick Connect token is protected by Windows Credential Manager. It is never
stored in the extension, repository or configuration file.

The installer registers the native-messaging connection for Chrome and Edge, the
local `jellyfin-vlc` protocol, the notification-area startup entry and the
Windows uninstall entry for the current user. It does not add a desktop
shortcut.
