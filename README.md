<p align="center">
  <img src="browser-extension/icons/icon128.png" width="96" alt="Icône Jellyfin VLC Bridge">
</p>

<h1 align="center">Jellyfin VLC Bridge</h1>

<p align="center">Vos films et séries Jellyfin dans VLC, depuis votre navigateur.</p>

<p align="center">
  <a href="https://github.com/CrySer66/jellyfin-vlc-bridge/releases/latest"><strong>1. Télécharger l’application Windows</strong></a>
  ·
  <a href="https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp"><strong>2. Ajouter l’extension Chrome</strong></a>
</p>

<p align="center">
  <a href="https://cryser66.github.io/jellyfin-vlc-bridge/fr/">Site officiel et démo interactive</a>
  · <a href="https://cryser66.github.io/jellyfin-vlc-bridge/fr/#help">Dépannage</a>
  · <a href="README.en.md">English</a>
  · <a href="https://cryser66.github.io/jellyfin-vlc-bridge/es/">Español</a>
</p>

Jellyfin VLC Bridge ajoute le bouton **Lire avec VLC** dans votre navigateur. Vous choisissez un film ou une série sur Jellyfin, puis regardez la vidéo dans VLC sur votre PC. Votre progression est enregistrée dans Jellyfin.

**Il vous faut :** Windows 10 ou 11 en 64 bits (x64), [VLC](https://www.videolan.org/vlc/), Google Chrome et un serveur Jellyfin auquel vous avez accès, avec Quick Connect activé.

<p align="center">
  <img src="site/public/assets/bridge-fr.png" width="820" alt="Vue d’ensemble du centre de contrôle Windows de Jellyfin VLC Bridge">
</p>

[Voir les captures de l’extension Chrome 1.11.0](assets/chrome-web-store/1.11.0/)

## Pour commencer

1. **Installez l’application Windows.** Sur la page de téléchargement ci-dessus, ouvrez le fichier qui se termine par **`-Setup.exe`** et suivez l’assistant.
2. **Connectez Jellyfin.** Saisissez l’adresse de votre serveur. L’assistant affiche un code à autoriser dans **Jellyfin → Paramètres → Quick Connect**.
3. **Ajoutez l’extension Chrome et lancez une vidéo.** Utilisez le second lien ci-dessus, rechargez Jellyfin, ouvrez un film ou un épisode et cliquez sur **Lire avec VLC**. Choisissez vos options, puis **Lancer dans VLC**.

L’application et l’extension sont toutes les deux nécessaires. L’installation du Bridge ne demande pas de droits administrateur. Une mise à jour conserve votre connexion et vos réglages.

## Pendant la lecture

- Reprenez là où vous en étiez, ou repartez du début.
- Retrouvez votre progression et vos épisodes vus dans Jellyfin.
- Enchaînez les épisodes d’une saison ou les films d’une collection.
- Choisissez la version du média, par exemple 1080p ou 4K, lorsqu’elle existe.

Le centre de contrôle Windows et l’extension proposent le français, l’anglais et l’espagnol. Dans le centre de contrôle, le menu **Langue** suit Windows par défaut. Choisissez **Español** pour passer immédiatement en espagnol. Les pistes audio et les sous-titres se choisissent dans VLC.

## Besoin d’aide ?

Ouvrez **Jellyfin VLC Bridge** depuis le menu Démarrer et cliquez sur **Tester la lecture**. Une vidéo muette de six secondes permet de vérifier la connexion et le démarrage de VLC sans toucher à votre historique.

Consultez le [guide d’installation et de dépannage](INSTALLATION.md). Si Windows affiche SmartScreen, lisez le [guide de vérification du téléchargement](docs/VERIFY_DOWNLOADS.md) : l’application ne possède pas encore de signature Windows.

Pour signaler un problème, utilisez [le formulaire d’assistance](https://github.com/CrySer66/jellyfin-vlc-bridge/issues/new/choose).

## Pour aller plus loin

- [Compatibilité avec Jellyfin](docs/COMPATIBILITY.md) · [Historique des versions](CHANGELOG.md)
- [Vie privée](PRIVACY.md) · [Sécurité](SECURITY.md)
- [Développement](docs/DEVELOPMENT.md) · [Contribuer](CONTRIBUTING.md) · [Distribution](docs/DISTRIBUTION.md)

Sans publicité ni télémétrie. Le projet est indépendant de Jellyfin, VideoLAN, Google et Microsoft, et distribué sous [licence MIT](LICENSE).
