"""Ajoute une version au manifest.json lu par Jellyfin (ou la remplace si elle existe déjà)."""

import argparse
import hashlib
import json
from datetime import datetime, timezone
from pathlib import Path

PLUGIN = {
    "guid": "514746b0-a95a-4aee-90cb-8c56ad432a31",
    "name": "Release Check",
    "overview": "Tells you when a new Jellyfin release is out and translates its release notes",
    "description": "Shows on the dashboard when a new Jellyfin release is available and displays its release notes "
    "translated into your interface language (Google, LibreTranslate or DeepL). Notifies administrators in their "
    "Jellyfin sessions and, optionally, via ntfy, Discord, Telegram or a webhook.",
    "category": "General",
    # Image affichée par Jellyfin dans le catalogue et la liste des plugins installés.
    "imageUrl": "https://raw.githubusercontent.com/abarthau/jellyfin-plugin-release-check/main/docs/images/logo.png",
}

parser = argparse.ArgumentParser()
parser.add_argument("--manifest", type=Path, default=Path("manifest.json"))
parser.add_argument("--zip", type=Path, required=True)
parser.add_argument("--version", required=True)
parser.add_argument("--target-abi", required=True)
parser.add_argument("--source-url", required=True)
parser.add_argument("--owner", required=True)
parser.add_argument("--changelog", default="")
args = parser.parse_args()

manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
previous = next((p for p in manifest if p["guid"] == PLUGIN["guid"]), {"versions": []})

release = {
    "version": args.version,
    "changelog": args.changelog,
    "targetAbi": args.target_abi,
    "sourceUrl": args.source_url,
    # Jellyfin vérifie les paquets avec une empreinte MD5.
    "checksum": hashlib.md5(args.zip.read_bytes()).hexdigest(),
    "timestamp": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
}
versions = [release] + [v for v in previous["versions"] if v["version"] != args.version]
versions.sort(key=lambda v: tuple(map(int, v["version"].split("."))), reverse=True)

entry = {**PLUGIN, "owner": args.owner, "versions": versions}
others = [p for p in manifest if p["guid"] != PLUGIN["guid"]]
args.manifest.write_text(
    json.dumps(others + [entry], ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
)
