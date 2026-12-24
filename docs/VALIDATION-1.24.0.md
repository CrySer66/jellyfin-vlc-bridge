# Jellyfin VLC Bridge 1.24.0 et Chrome 1.12.0

La version Windows et l’extension Chrome sont distribuées séparément.

## Ce qui change

Dans le panneau de l’extension, **Lecture en un clic** est désactivée à la première utilisation. Une fois activée, elle utilise les choix enregistrés. Pour un film sans préférence, elle reprend à la position connue. **Maj + clic** sur **Lire avec VLC** affiche les options. Une série, une saison, un épisode ou une collection nécessite d’abord un choix d’étendue mémorisé. Le sélecteur reste affiché lorsque l’aperçu propose plusieurs versions.

**Tester la lecture** est disponible depuis Windows et le panneau Chrome. Le Bridge vérifie le compte Jellyfin et fait lire à VLC une vidéo muette de six secondes via le relais HTTP local. Il vérifie l’avancement du décodage et la sortie du lecteur. Rouvrir rapidement le panneau Chrome permet de retrouver le résultat tant que le service de l’extension est actif.

Les deux options Chrome nécessitent le Bridge 1.24.0 et l’extension 1.12.0. Avec l’application 1.23.0, l’extension conserve le parcours classique.

## Problèmes corrigés

- **Reprise à zéro après une lecture courte.** Sur Jellyfin 12.4.0, une lecture de 12 secondes s’est terminée avec une position à zéro. Le Bridge relève désormais la position locale chaque seconde pour un film et garde la dernière valeur utile pendant l’arrêt. Les rapports périodiques au serveur restent espacés de dix secondes. Une mise en pause ou une reprise déclenche également un rapport.
- **Lancement annoncé trop tôt.** Lorsque le suivi est actif, le Bridge attend un état de lecture avant de confirmer à Chrome. Une sortie prématurée de VLC déclenche un message. Si l’interface de suivi ne répond pas mais que VLC reste ouvert, le Bridge laisse la lecture continuer.
- **Clic répété ou changement de fiche pendant la préparation.** Le bouton est temporairement verrouillé. Une réponse arrivée après un changement de fiche ne lance pas l’ancien média. Une nouvelle tentative après erreur recharge les options avant le lancement.
- **Diagnostic.** Les messages distinguent notamment les problèmes de compte, de réseau, de chemin VLC, de partage SMB et de version de média. Windows contrôle les deux intégrations après une réparation. Les mises à jour concurrentes des préférences sont sérialisées.

## Contrôles effectués

| Contrôle | Résultat |
|---|---|
| Jellyfin 10.11.11 et VLC 3.0.24 | Lecture HTTP, arrêt, reprise et nouvel arrêt validés. Dernière paire de lectures à 24 → 36 → 48 secondes. |
| Jellyfin 12.4.0 et VLC 3.0.24 | Même parcours validé. Dernière paire à 48 → 60 → 72 secondes. |
| Vidéo de démonstration | Décodage confirmé sur les deux environnements. Position du film inchangée avant et après le test. |
| Tests .NET | 61 tests réussis, dont les séries, les collections, les versions, les préférences et la sortie prématurée du lecteur. |
| Chrome | Tests JavaScript et navigateur sur pages locales, commande directe, double-clic, Maj + clic, choix 1080p ou 4K, reprise après erreur, ancien Bridge, navigation et panneau en trois langues. |
| Application Windows | Vues française et anglaise, contrôles du paquet autonome, installation et désinstallation en environnement isolé, restauration après échec. |

Les deux serveurs de test ont utilisé des comptes fictifs, un film synthétique de deux minutes et des seuils de reprise adaptés à sa durée. Les essais réels ont utilisé le moteur du Bridge et VLC sans fenêtre. Dans Chrome, le canal natif et la médiathèque ont été simulés. Les tests de séries, de collections et de sélection de version ont utilisé des données de démonstration. La vidéo intégrée ne vérifie pas les droits de lecture sur un fichier donné, les partages SMB ni l’affichage matériel à l’écran.

## Refaire les vérifications locales

Après la compilation en configuration Release, exécuter depuis la racine du dépôt les commandes suivantes. Le test navigateur facultatif utilise Playwright et Chrome dans un profil temporaire.

```powershell
dotnet tests/JellyfinVlcBridge.Tests/bin/Release/net10.0/JellyfinVlcBridge.Tests.dll
node tests/extension-tests.js
node tests/extension-browser.cjs
./tools/Test-DesktopControl.ps1
./tools/Test-VersionConsistency.ps1
```

Le test suivant utilise le VLC indiqué pour décoder la vidéo embarquée via le relais, sans interroger un serveur Jellyfin.

```powershell
dotnet tests/JellyfinVlcBridge.Tests/bin/Release/net10.0/JellyfinVlcBridge.Tests.dll --sample-vlc "C:\Program Files\VideoLAN\VLC\vlc.exe"
```

La commande `playback-test --json` du Bridge vérifie aussi le compte Jellyfin configuré. Le champ `passed` indique le résultat du test. Le fichier MP4 fait partie des ressources de l’application. Le script facultatif `tools/Build-PlaybackSample.cjs` le régénère avec Sharp et FFmpeg.

## Vérification dans Jellyfin Web

Sur Jellyfin 12.4.0 et VLC 3.0.24, le Bridge installé et la seule extension 1.12.0 chargée dans Chrome ont permis de vérifier la lecture en un clic, le raccourci Maj + clic, la pause, la reprise après rechargement et le passage automatique à l’épisode suivant. Sur les lectures mesurées, l’écart entre les positions de VLC et de Jellyfin ne dépassait pas une seconde. Les essais ont utilisé VLC sans son ni affichage. La sélection de plusieurs versions d’un même titre a été testée sur des données de démonstration.

Pour reproduire cet essai, activez une seule copie de l’extension et rechargez Jellyfin. Une copie locale et une copie du Store actives en même temps peuvent modifier le même bouton.
