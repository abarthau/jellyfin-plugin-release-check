<p align="center">
  <img src="docs/images/banner-en.svg" alt="Release Check: what's new in Jellyfin, right on your dashboard, in your language" width="100%">
</p>

<p align="center">
  <a href="https://github.com/abarthau/jellyfin-plugin-release-check/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/abarthau/jellyfin-plugin-release-check?label=release&color=8a5cf0"></a>
  <img alt="Jellyfin 12.4+" src="https://img.shields.io/badge/Jellyfin-12.4%2B-00a4dc">
  <a href="LICENSE"><img alt="GPL-3.0 license" src="https://img.shields.io/github/license/abarthau/jellyfin-plugin-release-check?color=555"></a>
  <a href="https://github.com/abarthau/jellyfin-plugin-release-check/wiki/English"><img alt="Documentation" src="https://img.shields.io/badge/docs-wiki-555"></a>
</p>

<p align="center"><b>🇬🇧 English</b> · <a href="README.fr.md">🇫🇷 Français</a></p>

# Release Check for Jellyfin

A Jellyfin plugin that:

- **shows a banner on the dashboard** when a new Jellyfin release is available (at the top of the dashboard home page, for administrators);
- **displays the release notes on demand** for every version newer than the installed one, **translated into each administrator's interface language**, with a button to switch back to the original text;
- adds an entry to the **activity log** for each new release (can be turned off);
- **notifies administrators**: a message in their Jellyfin sessions (web, mobile, TV), and optionally a **ntfy**, **Discord**, **Telegram** or **webhook** notification with an excerpt of the translated release notes.

Releases are read from GitHub (`jellyfin/jellyfin` by default). The banner, the release notes window and the plugin page are available in English, French, German, Spanish, Italian, Portuguese and Dutch; release notes can be translated into any language supported by the chosen service.

<p align="center"><img src="docs/images/how-it-works-en.svg" alt="How it works: GitHub, Release Check, then dashboard banner, plugin page and activity log" width="760"></p>

📖 Full documentation: [project wiki](https://github.com/abarthau/jellyfin-plugin-release-check/wiki/English).

## Installation

### From the plugin repository (recommended)

1. In Jellyfin: **Dashboard → Plugins → Repositories → +**.
2. Name: `Release Check`, URL:
   `https://raw.githubusercontent.com/abarthau/jellyfin-plugin-release-check/main/manifest.json`
3. In the **Catalog**, install **Release Check**, then restart Jellyfin.

### Manually

Download the zip of the latest [release](https://github.com/abarthau/jellyfin-plugin-release-check/releases), put `Jellyfin.Plugin.ReleaseCheck.dll` in a `plugins/ReleaseCheck` folder of your Jellyfin configuration, then restart.

Jellyfin **12.4** or later is required.

## Usage

<p align="center"><img src="docs/images/dashboard-banner-en.svg" alt="“Jellyfin 12.5.0 is available” banner on the dashboard" width="760"></p>

<p align="center"><img src="docs/images/plugin-page-en.svg" alt="Plugin page: status, latest translated changelog, settings" width="760"></p>

- **Banner**: on the dashboard home page, when an update exists. *See what's new* opens the release notes window; *Hide* hides the banner until the next release.
- **Plugin page** (dashboard menu → *Release Check*): check status and a *Check now* button, then the latest translated changelog, then the settings in a collapsible panel (Check, Display, Translation and Notifications tabs). Like the banner, it follows your interface language.
- **Notifications**: each administrator gets a message once per release in their open Jellyfin sessions, or at their next sign-in. Optionally, the new release is also sent to ntfy, Discord, Telegram or a JSON webhook (Home Assistant, n8n, Apprise…). A button sends a test notification.
- **Scheduled task** *Check for a new Jellyfin release*: at startup, then every 6 hours (configurable in Scheduled Tasks).

### Banner display

At startup, the plugin adds a `<script>` tag to the web client's `index.html`. It is added back automatically after a Jellyfin update.

If that file is read-only (official Docker image, read-only packages), install the [File Transformation](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation) plugin: Release Check uses it automatically and patches the page on the fly, without touching the disk. The plugin page, the activity log and the scheduled task work in every case.

## Translation

<p align="center"><img src="docs/images/translation-en.svg" alt="English release notes translated into German, formatting preserved" width="760"></p>

| Service | Key | Notes |
|---|---|---|
| **Google Translate** (default) | none | Free, unofficial service; Google may throttle or block it. |
| **LibreTranslate** | depends on the server | Free software and self-hostable; the public `libretranslate.com` server requires a key. |
| **DeepL** | required | Free keys (`…:fx`) are detected automatically. |
| None | — | Notes are shown in English. |

The language is chosen in this order: the one forced in the settings, the user's interface language, the server language. Translations are kept in memory until the server restarts (or until *Check now*).

Markdown is translated line by line: headings, lists, code blocks, links, `@authors`, `#1234` numbers and version numbers are left untouched.

## Development

Requirements: .NET 10 SDK.

```powershell
dotnet run --project tests
```

```powershell
dotnet run --project tests -- --live de
```

The second command downloads the latest Jellyfin release notes and translates them with Google, to check the real result.

```powershell
dotnet build Jellyfin.Plugin.ReleaseCheck -c Release
```

### Publishing a release

On GitHub: **Actions → Publier une version → Run workflow**, with the version number (e.g. `1.2.0`) and the changelog. The workflow builds the plugin, creates the release with the zip and updates `manifest.json`.

To follow a new Jellyfin version, update the `Jellyfin.Controller` / `Jellyfin.Model` packages in the `.csproj` and `TARGET_ABI` in `.github/workflows/release.yml`.

### API

All routes except the script require an administrator.

| Route | Purpose |
|---|---|
| `GET /ReleaseCheck/Status` | Installed version, newer releases, latest release, last check date |
| `POST /ReleaseCheck/Check` | Queries GitHub right away |
| `GET /ReleaseCheck/Changelog?tag=v12.5.0&lang=de` | Release notes, original and translated |
| `POST /ReleaseCheck/TestNotification` | Sends a test notification (caller's sessions and external service); returns the errors |
| `GET /ReleaseCheck/ClientScript` | Banner script (public) |

## License

[GPL-3.0](LICENSE)
