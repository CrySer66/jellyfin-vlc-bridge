# Politique de confidentialité — Jellyfin VLC Bridge

Dernière mise à jour : 23 décembre 2026

## Résumé

Jellyfin VLC Bridge traite uniquement les informations nécessaires à son fonctionnement sur l'appareil de l'utilisateur. Le développeur ne collecte, ne conserve, ne vend et ne partage aucune donnée personnelle.

## Informations traitées localement

Lorsque l'utilisateur consulte une fiche vidéo Jellyfin, l'extension examine l'adresse de la page et la présence des commandes de lecture afin d'afficher le bouton « Lire avec VLC ». Après un clic explicite, elle transmet l'identifiant technique du média et les choix de lecture au programme Jellyfin VLC Bridge installé sur le même ordinateur, grâce à la messagerie native de Chrome. Le programme renvoie localement les titres, durées et positions de reprise nécessaires à l'aperçu de la liste de lecture.

À partir de l’extension 1.10.0, l’ouverture du panneau dans Chrome demande au Bridge un diagnostic local. Le Bridge vérifie la connexion au serveur Jellyfin configuré et la présence de VLC. Seuls la version du Bridge et des indicateurs d’état retournent au panneau, sans adresse de serveur, nom de compte ni jeton.

Si l'utilisateur active explicitement l'option « Retenir ces choix », l'application compagnon enregistre uniquement, sur cet ordinateur, le choix entre reprise et redémarrage ainsi que l'étendue préférée pour chaque type de contenu. Ces préférences ne contiennent ni jeton Jellyfin, ni historique de lecture, ni titre de média, et ne sont pas transmises au développeur.

Le réglage facultatif « Lecture en un clic » est commun aux navigateurs de ce profil Windows. Le Bridge le conserve dans le même fichier local de préférences. « Tester la lecture » vérifie le compte sur le serveur Jellyfin configuré et lit une vidéo muette embarquée via un relais sur ce PC. La démo ne crée aucune session de lecture Jellyfin. L’extension garde temporairement le résultat du test en mémoire pour permettre de le consulter à la réouverture du panneau.

La préférence de langue (`auto`, `fr`, `en` ou `es`) est elle aussi conservée uniquement dans le profil Windows local. Elle ne contient aucune donnée personnelle et n’est envoyée à aucun service.

Le centre de contrôle peut créer, uniquement à la demande de l’utilisateur, un
paquet d’assistance ZIP enregistré à l’emplacement choisi. Il contient un état
technique et une copie limitée des journaux récents. Avant l’enregistrement,
l’application retire les jetons, identifiants Jellyfin, adresses de serveur et
chemins Windows personnels connus. Ce fichier n’est jamais envoyé
automatiquement : l’utilisateur décide seul de le conserver ou de le joindre à
une demande d’assistance.

Ces opérations peuvent relever des catégories « activité de navigation Web » et « contenu du site Web » dans les déclarations du Chrome Web Store. Elles sont limitées à la page Jellyfin en cours, restent locales et servent exclusivement à la fonctionnalité demandée par l'utilisateur.

## Communication avec Jellyfin

L'application compagnon communique avec le serveur Jellyfin choisi et configuré par l'utilisateur afin d'obtenir le flux du média et de synchroniser la progression. Ce serveur n'est ni fourni ni contrôlé par le développeur de l'extension. Les informations de connexion sont gérées séparément par l'application locale.

## Absence de collecte par le développeur

L'extension ne contient aucun système publicitaire, outil d'analyse, traceur ou service de télémétrie. Elle n'envoie aucune information au développeur et ne transfère aucune donnée à un service publicitaire ou à un autre tiers. Elle ne vend aucune donnée et ne les utilise pas pour établir un profil, déterminer une solvabilité ou proposer de la publicité.

## Conservation et suppression

L'extension ne conserve pas d'historique de navigation ni de copie du contenu Jellyfin. Les informations affichées dans l'aperçu restent en mémoire uniquement pendant l'ouverture de la fenêtre de lecture. Sa suppression arrête immédiatement son accès aux pages Jellyfin. Les préférences facultatives et les autres informations enregistrées par l'application compagnon peuvent être supprimées en choisissant la désinstallation complète de Jellyfin VLC Bridge.

## Modifications

Cette politique sera mise à jour si le fonctionnement de l'extension ou son utilisation des données change.
