# Guide d'installation

[English](INSTALLATION.en.md) · [Retour à l’accueil](README.md)

Suivez les étapes ci-dessous pour installer l’application Windows, ajouter
l’extension Chrome et lancer votre première vidéo. Les options WinGet et
d’installation automatisée sont regroupées à la fin du guide.

## Prérequis

- Windows 10 ou Windows 11 en 64 bits (x64) ;
- VLC Media Player ;
- Google Chrome ;
- un serveur Jellyfin accessible depuis le PC ;
- Quick Connect activé dans Jellyfin.

L'environnement .NET nécessaire est déjà inclus dans l'application. Il n'y a rien d'autre à installer que VLC et l'extension Chrome.

## Installer le Bridge

1. Téléchargez `JellyfinVlcBridge-<version>-Setup.exe` depuis la [dernière Release GitHub](https://github.com/CrySer66/jellyfin-vlc-bridge/releases/latest).
2. Lancez le fichier.
3. Saisissez l'adresse de Jellyfin, par exemple `http://192.168.1.25:8096`.
4. L'assistant affiche un code Quick Connect temporaire.
5. Dans Jellyfin, ouvrez **Paramètres → Quick Connect**, saisissez le code et confirmez.
6. Attendez le message **Installation terminée avec succès**.

L’application Windows, l’installateur et le désinstallateur sont disponibles en français, en anglais et en espagnol depuis la version 1.24.1. Pour changer de langue, ouvrez le menu **Langue** en bas à gauche du centre de contrôle. Votre choix est mémorisé. **Automatique** suit la langue de Windows et utilise l’anglais pour les autres langues.

Une réinstallation par-dessus une version existante affiche l'adresse Jellyfin actuelle et conserve automatiquement la connexion. Le champ est verrouillé pour éviter de saisir accidentellement une autre adresse.

Pour utiliser un autre serveur, cliquez sur **Changer de serveur Jellyfin** et autorisez le nouveau code Quick Connect. L’ancienne connexion est conservée jusqu’à la réussite de la nouvelle connexion.

## Installer l'extension Chrome

Après une première installation, cliquez sur **Ouvrir Chrome Web Store** dans l’assistant. Sur la fiche de l’extension, cliquez sur **Ajouter à Chrome**, puis confirmez.

Si l’assistant est fermé ou si ce bouton n’est pas affiché après une mise à jour, ouvrez directement la fiche officielle :

[Jellyfin VLC Bridge sur le Chrome Web Store](https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp)

L'extension est disponible publiquement sur le Chrome Web Store et recevra automatiquement les mises à jour validées par Google.

Cliquez sur son icône dans la barre d'outils Chrome pour vérifier la liaison avec l'application Windows. Le statut **Application connectée** confirme cette liaison ; le centre de contrôle vérifie séparément Jellyfin et VLC. Si l'application est introuvable, utilisez le téléchargement proposé. En cas de problème temporaire de liaison, cliquez sur **Réessayer**.

## Tester la connexion

Ouvrez l’extension dans Chrome puis cliquez sur **Tester la connexion** dans le centre de contrôle. Le test vérifie l’accès au compte Jellyfin, la présence de VLC et la liaison avec Chrome sans lancer de vidéo. **En veille** signifie que l’extension a déjà répondu mais que son dernier contact remonte à plus de 50 secondes. Ouvrez à nouveau l’extension pour confirmer la liaison.

Avec le Bridge 1.22.0 et l’extension 1.10.0, les trois états sont aussi visibles dans Chrome. Les versions antérieures de l’extension continuent à fonctionner. Les recommandations de mise à jour du serveur et de VLC utilisent les versions de référence fournies avec le Bridge. Sauvegardez le serveur avant sa mise à jour.

## Tester la lecture et activer le mode en un clic

À partir de la version Windows 1.24.0, **Tester la lecture** vérifie votre connexion Jellyfin, puis lance une vidéo muette de six secondes dans VLC. Laissez-la se terminer. Elle est intégrée au Bridge et passe par le relais HTTP local. Le test ne modifie pas votre historique Jellyfin. Il ne vérifie ni les droits sur un film précis ni les partages SMB.

À partir de la version 1.12.0 de l’extension, le même test est disponible dans le panneau Chrome. Si VLC ferme le panneau en passant au premier plan, rouvrez-le dès la fin du test pour consulter le résultat.

Dans ce panneau, activez **Lecture en un clic** pour lancer directement les films dans VLC. Le réglage est désactivé par défaut. **Maj + clic** sur **Lire avec VLC** affiche toujours les options. Pour une série ou un épisode, choisissez d’abord les éléments à lire et cochez **Retenir ces choix**. Le Bridge demande encore confirmation si plusieurs versions sont proposées. Désactivez le mode à tout moment dans le panneau.

## Première lecture

1. Rechargez la page Jellyfin.
2. Ouvrez un film, un épisode, une saison, une série ou une collection.
3. Cliquez sur **Lire avec VLC**.
4. Choisissez de reprendre ou de recommencer et, pour un groupe de médias, les éléments à lire. Si plusieurs versions existent, choisissez celle que vous souhaitez regarder.
5. Cliquez sur **Lancer dans VLC**.

Pour une série ou une saison, vous pouvez commencer au prochain épisode Jellyfin ou repartir du début. Les éléments choisis sont préparés dans la même liste de lecture VLC.

Le Bridge reste actif silencieusement pendant la lecture : aucune fenêtre CMD n'est nécessaire. Les informations de diagnostic restent accessibles depuis le Centre de contrôle.

## Centre de contrôle

Ouvrez **Jellyfin VLC Bridge** depuis le menu Démarrer. La fenêtre indique immédiatement si Jellyfin, VLC et l’intégration Chrome/Edge sont prêts.

Après l’installation, une icône Jellyfin VLC Bridge démarre discrètement près de
l’horloge Windows. Le bouton **Réduire** conserve la fenêtre dans la barre des
tâches, tandis que la croix **Fermer** la masque près de l’horloge. Un double-clic
sur l’icône rouvre le centre de contrôle ; son menu permet aussi
d’actualiser le diagnostic ou de quitter l’icône jusqu’à la prochaine ouverture
de session. La lecture depuis l’extension reste disponible même si cette icône
est quittée.

- **Réparer navigateur** réenregistre la communication locale avec l'extension ;
- **Réglages → Options avancées** permet de choisir HTTP Direct Play ou SMB et le chemin de VLC ;
- **Copier un diagnostic sans secret** prépare les versions de l'application et de VLC ainsi que les informations utiles, sans jeton ni identifiant utilisateur ;
- **Créer un paquet d’assistance** enregistre un ZIP contenant le diagnostic et les journaux récents expurgés, prêt à être joint à une Issue GitHub ;
- **Aide et signaler un bug** ouvre les guides et formulaires officiels du projet.

Lorsqu’un contrôle échoue, la carte concernée indique la cause probable et
l’action conseillée. Le paquet d’assistance retire automatiquement les jetons,
identifiants Jellyfin, adresses serveur et chemins Windows personnels.

## Mise à jour

Le centre de contrôle vérifie automatiquement la dernière Release du dépôt officiel `cryser66/jellyfin-vlc-bridge`. Lorsqu'une nouvelle version est disponible, cliquez sur **Installer**. Le Bridge télécharge l'installateur officiel, ferme sa fenêtre puis lance la mise à jour.

Les fichiers du programme sont remplacés, tandis que la configuration, le jeton Quick Connect et les réglages sont conservés.

L'extension est mise à jour automatiquement par le Chrome Web Store.

### Après une mise à jour vers Jellyfin 12

1. Installez le Bridge **1.18.1 ou ultérieur** par-dessus l’installation actuelle. La connexion et les réglages sont conservés.
2. Vérifiez la version de l’extension dans `chrome://extensions` : **1.8.1 ou ultérieure** affiche les erreurs de préparation dans la fenêtre de lecture. Sa diffusion sur le Chrome Web Store est indépendante de celle du Bridge.
3. Rechargez complètement les onglets Jellyfin avec **Ctrl+Maj+R**, ouvrez un film ou un épisode, puis choisissez **Lire avec VLC → Lancer dans VLC**.

Si la fenêtre signale encore une connexion refusée, ouvrez le centre de contrôle et actualisez le diagnostic. Ne refaites Quick Connect que si le diagnostic demande de reconnecter le serveur. Les contrôles des anciennes et nouvelles versions sont détaillés dans le [guide de compatibilité](docs/COMPATIBILITY.md#jellyfin-10x-et-12).

## Dépannage rapide

### Le bouton n'apparaît pas

- vérifiez que l'extension est installée et activée dans `chrome://extensions` ;
- rechargez complètement Jellyfin ;
- ouvrez une fiche possédant réellement une action de lecture.

### Le bouton apparaît, mais VLC ne démarre pas

- vérifiez que vous avez confirmé avec **Lancer dans VLC** dans la fenêtre de lecture ;
- ouvrez **Jellyfin VLC Bridge** depuis le menu Démarrer et suivez l’action proposée : installer VLC, connecter Jellyfin ou réessayer la vérification ;
- si la liaison au navigateur est signalée comme incomplète, ouvrez **Diagnostic → Réparer navigateur**, puis rechargez Jellyfin.

### Quick Connect ne fonctionne pas

- vérifiez l'adresse du serveur ;
- activez Quick Connect dans l'administration Jellyfin ;
- vérifiez que le PC peut ouvrir Jellyfin dans son navigateur.

### L'antivirus ou SmartScreen affiche un avertissement

L’installateur ne possède pas encore de signature Windows. Téléchargez-le depuis la page officielle et suivez le [guide de vérification](docs/VERIFY_DOWNLOADS.md) avant de répondre à l’avertissement.

## Désinstallation

Ouvrez :

```text
Paramètres Windows → Applications → Applications installées → Jellyfin VLC Bridge
```

Le désinstallateur propose :

- **Conserver la connexion** pour une future réinstallation ;
- **Tout effacer** pour supprimer également la configuration et le jeton Jellyfin.

Chrome gère l'extension séparément. Pour la retirer, ouvrez `chrome://extensions`.

## Installer avec WinGet (facultatif)

La version 1.18.0 a été [acceptée dans le dépôt communautaire WinGet le 31 août 2026](https://github.com/microsoft/winget-pkgs/pull/413912). Lors de notre vérification du même jour, le catalogue actualisé ne la proposait pas encore. Il n'est pas nécessaire de désinstaller le Bridge ni de modifier votre configuration.

Dans PowerShell ou Terminal Windows, vérifiez d'abord la disponibilité, sans rien installer :

```powershell
winget source update --name winget
winget show --id CrySer66.JellyfinVlcBridge --exact --source winget
```

Si WinGet répond **Aucun package ne correspond aux critères sélectionnés**, réessayez plus tard ou utilisez l'installateur GitHub ci-dessus. Si la commande `winget` est introuvable, consultez le [guide Microsoft](https://learn.microsoft.com/windows/package-manager/winget/) ou utilisez l'installation classique. Ne désactivez pas les vérifications de sécurité et ne réinitialisez pas les sources pour contourner l'attente.

Lorsque la fiche est disponible, vous pouvez installer le Bridge avec :

```powershell
winget install --id CrySer66.JellyfinVlcBridge --exact --source winget --silent
```

Cette commande utilise le même installateur officiel hébergé sur GitHub. WinGet vérifie son empreinte et le manifeste déclare **VideoLAN.VLC** comme dépendance. VLC peut demander une autorisation administrateur s'il doit être installé ; le Bridge reste installé pour l'utilisateur courant. Lisez les éventuelles demandes d'accord affichées par WinGet.

Le mode silencieux n'ouvre ni navigateur ni fenêtre de connexion. Une fois l'installation terminée :

1. Ouvrez **Jellyfin VLC Bridge** depuis le menu Démarrer et connectez votre serveur avec **Quick Connect**.
2. Installez l'[extension Chrome officielle](https://chromewebstore.google.com/detail/hkjbodgdbjhignhlbecchiigcfigpidp) séparément.
3. Rechargez Jellyfin et essayez **Lire avec VLC** sur un film ou un épisode.

Pour une future mise à jour disponible dans WinGet, fermez le centre de contrôle et terminez les lectures en cours, puis utilisez :

```powershell
winget upgrade --id CrySer66.JellyfinVlcBridge --exact --source winget --silent
```

Le jeton Quick Connect et les réglages sont conservés. Les versions WinGet peuvent arriver après les Releases GitHub : **aucune mise à jour disponible** n'est donc pas forcément une erreur. Les mises à jour intégrées au centre de contrôle restent utilisables ; ne lancez pas les deux méthodes simultanément.

Pour désinstaller, utilisez **Paramètres Windows → Applications → Jellyfin VLC Bridge**, comme décrit dans la rubrique [Désinstallation](#désinstallation). WinGet ne remplace ni la gestion de l'extension par Chrome, ni une signature Authenticode : il ne garantit pas la disparition de SmartScreen.

Références Microsoft : [installation](https://learn.microsoft.com/windows/package-manager/winget/install), [mise à jour](https://learn.microsoft.com/windows/package-manager/winget/upgrade).

## Installation automatisée (avancé)

Le Setup accepte `/quiet` pour les gestionnaires de paquets et les déploiements
non interactifs :

```powershell
.\JellyfinVlcBridge-<version>-Setup.exe /quiet
```

Ce mode installe les fichiers et l'intégration Windows, mais n'ouvre ni Chrome,
ni le centre de contrôle, ni Quick Connect. Lors de la première utilisation,
ouvrez **Jellyfin VLC Bridge** depuis le menu Démarrer et connectez votre serveur
avec Quick Connect. Une connexion déjà présente est conservée pendant une mise
à jour.

Les alias `/silent`, `/S`, `--quiet` et `--silent` sont également acceptés. La
désinstallation non interactive utilise automatiquement la commande Windows
`QuietUninstallString` et conserve la connexion par défaut. L'option technique
`-Silent -Purge` du script de désinstallation supprime aussi la configuration et
le jeton.

## Ce qui est ajouté sur Windows

Programme :

```text
%LOCALAPPDATA%\JellyfinVlcBridge\App
```

Configuration non secrète :

```text
%LOCALAPPDATA%\JellyfinVlcBridge\config.json
```

Le jeton Quick Connect est conservé dans le Gestionnaire d'identifiants Windows. Il n'est pas enregistré dans l'extension, le dépôt GitHub ou le fichier de configuration.

Intégrations créées pour l'utilisateur Windows actuel :

```text
HKCU\Software\Google\Chrome\NativeMessagingHosts\local.jellyfin_vlc_bridge
HKCU\Software\Microsoft\Edge\NativeMessagingHosts\local.jellyfin_vlc_bridge
HKCU\Software\Classes\jellyfin-vlc
HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\JellyfinVlcBridge
HKCU\Software\Microsoft\Windows\CurrentVersion\Run\JellyfinVlcBridge
```

Le menu Démarrer contient uniquement le centre de contrôle et la désinstallation. Aucun raccourci n'est ajouté sur le Bureau.
