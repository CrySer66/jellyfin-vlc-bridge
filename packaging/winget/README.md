# Publier Jellyfin VLC Bridge sur WinGet

Le [catalogue communautaire](https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CrySer66/JellyfinVlcBridge) utilise l’identifiant **CrySer66.JellyfinVlcBridge**.
Les [instructions d’installation](../../INSTALLATION.md#installer-avec-winget-facultatif) sont également [disponibles en anglais](../../INSTALLATION.en.md#install-with-winget-optional).

## Ce qui se passe après une publication

1. Après une publication Windows réussie, [Préparer WinGet](../../.github/workflows/winget.yml) récupère la dernière version stable publique. Il s’exécute aussi à la demande et lorsque ses outils changent sur la branche principale.
2. Le script contrôle le tag, la date UTC, les URL, la taille et les empreintes des fichiers publiés. Le SHA-256 du Setup doit également correspondre à la ligne unique de `SHA256SUMS.txt`. Le script ne lance jamais le Setup.
3. Le workflow conserve les cinq manifestes dans l’archive **winget-stable** pendant 30 jours. Ses droits GitHub sont limités à la lecture du dépôt. Une erreur WinGet ne modifie ni le tag ni les téléchargements Windows.
4. Sur Windows, la tâche du mainteneur vérifie le catalogue et les demandes GitHub avant de régénérer et valider les fichiers. La branche de soumission est créée dans `CrySer66/winget-pkgs`. L’ouverture de la demande chez Microsoft requiert une session GitHub du mainteneur. Le planificateur et cette session sont locaux au poste de publication.

## Notes de version

Le générateur lit la même section de `CHANGELOG.md` que la publication Windows.
Il prend la première nouveauté en français et les paragraphes commençant par
`**English** —` et `**Español** —`. Si une traduction manque, la fiche concernée
renvoie vers les notes de cette version sur GitHub.

## Relancer une étape sous PowerShell 7.2 ou ultérieur

Depuis la racine du projet, commencer par la vérification en lecture seule.

```powershell
./tools/Sync-WinGet.ps1 -CheckOnly
```

| Résultat | Suite |
|---|---|
| `Published` | Le dépôt Microsoft contient déjà cette version ou une plus récente. Contrôler ensuite le catalogue client. |
| `Pending` | Suivre la demande existante, y compris si un autre contributeur l’a ouverte. |
| `Review` | Examiner la demande fermée avant d’aller plus loin. |
| `Ready` | Préparer la branche si la publication Windows et ses tests sont réussis. |

```powershell
# Régénérer les YAML seuls dans outputs/winget, sans écriture sur GitHub.
./tools/Sync-WinGet.ps1
# Uniquement sur le poste du mainteneur avec WinGet et Git authentifié.
./tools/Sync-WinGet.ps1 -PushBranch
```

La deuxième commande revérifie les doublons avant l’envoi et renvoie le lien de comparaison. Si la branche existe, examiner le diff sans l’écraser. Vérifier que la demande cible `microsoft/winget-pkgs:master` et ajoute uniquement les cinq fichiers du dossier de la version. Respecter le modèle Microsoft et indiquer les tests réellement exécutés. En cas d’interruption après l’envoi, réutiliser la branche existante.

## Validation

- Lancer `./tools/Test-WinGetUpdate.ps1` pour tester les refus hors réseau.
- Sous Windows, `winget validate` peut signaler le commutateur de progression manquant. Seul cet avertissement précis est accepté. Le Setup prend en charge `/quiet`, sans mode silencieux avec progression. Toute autre erreur interrompt l’envoi.
- Réserver l’essai de `winget install --manifest` et les tests d’installation, mise à niveau et désinstallation à une machine de test. Vérifier VLC, la connexion Quick Connect et la conservation des réglages.
- Après fusion et publication par Microsoft, contrôler la disponibilité effective sur le poste.

```powershell
winget source update --name winget
winget show --id CrySer66.JellyfinVlcBridge --exact --source winget --versions
```

Les versions peuvent apparaître avec un décalage. Le contrôle de l’empreinte par WinGet ne remplace pas une signature Authenticode. En cas de doute, consulter le [guide de vérification](../../docs/VERIFY_DOWNLOADS.md).
