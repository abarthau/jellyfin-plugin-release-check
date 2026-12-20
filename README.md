# Release Check pour Jellyfin

Plugin Jellyfin qui :

- **signale sur le tableau de bord** qu'une nouvelle version de Jellyfin est disponible (bandeau en haut du tableau de bord, visible des administrateurs) ;
- **affiche à la demande les nouveautés** de toutes les versions plus récentes que celle installée, **traduites dans la langue de l'interface** de chaque administrateur, avec un bouton pour revenir au texte original ;
- ajoute une entrée au **journal d'activité** à chaque nouvelle version (désactivable).

Les versions sont lues sur GitHub (dépôt `jellyfin/jellyfin` par défaut). Le bandeau et la fenêtre des nouveautés sont traduits en français, anglais, allemand, espagnol, italien, portugais et néerlandais ; les notes de version sont traduites dans n'importe quelle langue prise en charge par le service choisi.

## Installation

### Depuis le dépôt de plugins (recommandé)

1. Dans Jellyfin : **Tableau de bord → Plugins → Dépôts → +**.
2. Nom : `Release Check`, adresse :
   `https://raw.githubusercontent.com/abarthau/jellyfin-plugin-release-check/main/manifest.json`
3. Dans le **Catalogue**, installez **Release Check**, puis redémarrez Jellyfin.

### À la main

Téléchargez le zip de la dernière [release](https://github.com/abarthau/jellyfin-plugin-release-check/releases), placez `Jellyfin.Plugin.ReleaseCheck.dll` dans un dossier `plugins/ReleaseCheck` de la configuration de Jellyfin, puis redémarrez.

Jellyfin **12.4** ou plus récent est nécessaire.

## Utilisation

- **Bandeau** : sur la page d'accueil du tableau de bord, quand une mise à jour existe. *Voir les nouveautés* ouvre la fenêtre des notes de version ; *Masquer* le cache jusqu'à la version suivante.
- **Page du plugin** (menu du tableau de bord → *Release Check*) : état de la vérification, bouton *Vérifier maintenant*, réglages.
- **Tâche planifiée** *Rechercher une nouvelle version de Jellyfin* : au démarrage puis toutes les 6 heures (modifiable dans les tâches planifiées).

### Affichage du bandeau

Au démarrage, le plugin ajoute une balise `<script>` à la page `index.html` de l'interface web. Elle est remise automatiquement après une mise à jour de Jellyfin.

Si ce fichier n'est pas modifiable (certaines images Docker, paquets en lecture seule), installez le plugin [File Transformation](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation) : Release Check l'utilise automatiquement et modifie alors la page à la volée, sans toucher au disque. La page du plugin, le journal d'activité et la tâche planifiée fonctionnent dans tous les cas.

## Traduction

| Service | Clé | Remarques |
|---|---|---|
| **Google Traduction** (par défaut) | aucune | Service gratuit non officiel, peut être limité ou bloqué par Google. |
| **LibreTranslate** | selon le serveur | Libre et auto-hébergeable ; le serveur public `libretranslate.com` demande une clé. |
| **DeepL** | obligatoire | Les clés gratuites (`…:fx`) sont reconnues automatiquement. |
| Aucune | — | Notes affichées en anglais. |

La langue utilisée est, dans l'ordre : celle imposée dans les réglages, celle de l'interface de l'utilisateur, celle du serveur. Les traductions sont gardées en mémoire jusqu'au redémarrage (ou jusqu'à *Vérifier maintenant*).

Le Markdown est traduit ligne par ligne : titres, listes, blocs de code, liens, `@auteurs`, numéros `#1234` et numéros de version ne sont pas modifiés.

## Développement

Prérequis : SDK .NET 10.

```powershell
dotnet run --project tests
```

```powershell
dotnet run --project tests -- --live fr
```

La seconde commande télécharge les dernières notes de version de Jellyfin et les traduit avec Google, pour juger du résultat réel.

```powershell
dotnet build Jellyfin.Plugin.ReleaseCheck -c Release
```

### Publier une version

Sur GitHub : **Actions → Publier une version → Run workflow**, avec le numéro (ex. `1.0.0`) et les nouveautés. Le workflow compile, crée la release avec le zip et met à jour `manifest.json`.

Pour suivre une nouvelle version de Jellyfin, mettez à jour les paquets `Jellyfin.Controller` / `Jellyfin.Model` du `.csproj` et `TARGET_ABI` dans `.github/workflows/release.yml`.

### API

Toutes les routes, sauf le script, sont réservées aux administrateurs.

| Route | Rôle |
|---|---|
| `GET /ReleaseCheck/Status` | Version installée, versions plus récentes, date de vérification |
| `POST /ReleaseCheck/Check` | Interroge GitHub immédiatement |
| `GET /ReleaseCheck/Changelog?tag=v12.5.0&lang=fr` | Notes d'une version, originales et traduites |
| `GET /ReleaseCheck/ClientScript` | Script du bandeau (public) |

## Licence

[AGPL-3.0](LICENSE)
