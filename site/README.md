# Site officiel de Jellyfin VLC Bridge

Le [site public](https://cryser66.github.io/jellyfin-vlc-bridge/) propose un guide en français, en anglais et en espagnol. La racine utilise la langue du navigateur ou le dernier choix explicite, enregistré localement. Les liens directs `fr/`, `en/` et `es/` restent dans la langue demandée.

## Prévisualisation

Depuis la racine du dépôt, avec Node.js 22 et Python 3, exécutez les commandes suivantes.

```sh
node site/build.mjs
node site/check.mjs
python -m http.server 8431 --bind 127.0.0.1 --directory outputs/website
```

Ouvrez [la prévisualisation locale](http://127.0.0.1:8431/). Après une modification, relancez les deux commandes Node.js et actualisez le navigateur. Vous pouvez passer un numéro de version sans préfixe aux deux scripts pour simuler une autre publication.

## Maintenance

- Les textes se trouvent dans `locales/`. Les fichiers sont intégrés au HTML lors de la construction. Gardez les mêmes clés dans chaque langue et ne placez que du contenu de confiance dans ces fichiers.
- La structure se trouve dans `template.html`, les icônes dans `icons.mjs`, les styles, les ressources et le comportement dans `public/`.
- La démo utilise un film fictif. Elle ne contacte ni le Bridge, ni VLC, ni un serveur Jellyfin. Les images du centre de contrôle viennent du mode de prévisualisation de l’application et emploient des données fictives.
- La police Plus Jakarta Sans est hébergée sur le site. Sa [licence OFL](public/assets/Plus-Jakarta-Sans-OFL.txt) accompagne les deux fichiers WOFF2 issus de `@fontsource-variable/plus-jakarta-sans` 5.3.1.

## Publication

Le [workflow Pages](../.github/workflows/pages.yml) vérifie les modifications du site en demande de fusion. Il publie uniquement depuis `main`, après une modification du site ou une publication Windows réussie. Il peut aussi être lancé manuellement depuis GitHub Actions sur `main`.

Le workflow récupère la dernière version publique sur GitHub puis contrôle la présence du fichier Setup avant de créer le site. Un échec conserve le site déjà en ligne. Seul le contenu généré dans `outputs/website/` est déployé. En cas de changement du nom du workflow de publication Windows, adaptez aussi la valeur de `workflow_run.workflows` dans `pages.yml`.
