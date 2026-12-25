# Distribution / Distribution roadmap

Cette feuille de route décrit l'ordre envisagé pour rendre Jellyfin VLC Bridge
plus simple à trouver, installer et vérifier. Elle ne promet ni date ni
acceptation par un magasin tiers.

Jellyfin VLC Bridge reste volontairement une application **Windows 10/11 x64**.
Des versions Linux ou macOS ne sont pas prévues tant qu'elles ne peuvent pas
être testées sérieusement.

## Versions et téléchargements

| Canal | État constaté |
|---|---|
| [Application Windows sur GitHub](https://github.com/CrySer66/jellyfin-vlc-bridge/releases/latest) | [Version 1.24.1](https://github.com/CrySer66/jellyfin-vlc-bridge/releases/tag/v1.24.1) publiée avec son installateur, son archive ZIP et ses empreintes SHA-256. |
| [Extension sur le Chrome Web Store](https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp) | La version 1.12.0 est publiée. |
| Versions des sources | Bridge 1.24.1 et extension 1.12.0. |

La publication Windows et la validation de l’extension sont indépendantes. Le Bridge 1.24.1 reste compatible avec l’extension 1.11.0.

## Étapes prévues

1. **GitHub Releases** — publier l'installateur et le ZIP avec
   `SHA256SUMS.txt` et des attestations GitHub. C'est la source officielle du
   programme Windows.
2. **WinGet** — la [demande pour la version 1.24.1](https://github.com/microsoft/winget-pkgs/pull/516819)
   ajoute les informations en espagnol. GitHub Actions prépare les manifestes
   des versions stables. La [procédure de soumission](../packaging/winget/README.md)
   vérifie les doublons avant l’envoi. Le [guide WinGet](../INSTALLATION.md#installer-avec-winget-facultatif)
   explique comment vérifier la version proposée par le catalogue.
3. **Microsoft Edge Add-ons** — préparer la fiche de l'extension, puis la
   soumettre une fois l'identifiant Microsoft obtenu. L'extension Chrome reste
   distribuée par le Chrome Web Store.
4. **MSIX / Microsoft Store** — étudier la compatibilité avec Native Messaging,
   les clés de registre utilisateur et le processus de mise à jour. Cette piste
   n'est pas annoncée comme disponible tant qu'un prototype complet n'a pas été
   validé.
5. **Signature Authenticode** — réévaluer SignPath ou une autre solution quand
   le projet disposera de davantage d'utilisateurs et d'un historique public
   plus solide.

Les liens officiels seront ajoutés aux guides uniquement après chaque
publication effective.

---

This roadmap describes the intended order for making Jellyfin VLC Bridge easier
to discover, install and verify. It does not promise a date or acceptance by any
third-party store.

Jellyfin VLC Bridge intentionally remains a **Windows 10/11 x64** application.
Linux and macOS builds are not planned while they cannot be tested properly.

## Versions and downloads

| Channel | Observed status |
|---|---|
| [Windows app on GitHub](https://github.com/CrySer66/jellyfin-vlc-bridge/releases/latest) | [Version 1.24.1](https://github.com/CrySer66/jellyfin-vlc-bridge/releases/tag/v1.24.1) includes the installer, ZIP archive and SHA-256 checksums. |
| [Chrome Web Store extension](https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp) | Version 1.12.0 is published. |
| Source versions | Bridge 1.24.1 and extension 1.12.0. |

Windows and Chrome have independent release cycles. Bridge 1.24.1 remains compatible with extension 1.11.0.

## Planned steps

1. **GitHub Releases** — publish the installer and ZIP with
   `SHA256SUMS.txt` and GitHub attestations. This is the official source for the
   Windows application.
2. **WinGet** — the [1.24.1 submission](https://github.com/microsoft/winget-pkgs/pull/516819)
   adds Spanish metadata. GitHub Actions prepares manifests for stable releases.
   The [submission process](../packaging/winget/README.md) checks for duplicates.
   See the [WinGet guide](../INSTALLATION.en.md#install-with-winget-optional)
   to check which version the catalog currently offers.
3. **Microsoft Edge Add-ons** — prepare the extension listing, then submit it
   once a Microsoft extension ID is available. The Chrome extension remains
   distributed through the Chrome Web Store.
4. **MSIX / Microsoft Store** — study compatibility with Native Messaging,
   per-user registry entries and the update process. This route will not be
   announced as available until a complete prototype has been validated.
5. **Authenticode signing** — reconsider SignPath or another solution after the
   project has gained more users and a stronger public track record.

Official links will be added to the guides only after each publication is
actually available.
