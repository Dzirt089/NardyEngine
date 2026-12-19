#!/usr/bin/env python3
"""Собирает update.json для плавающего релиза latest из файлов dist/ (этап 26)."""
from __future__ import annotations

import argparse
import hashlib
import json
from datetime import datetime, timezone
from pathlib import Path
from urllib.parse import quote


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Сформировать update.json обновлений Nardy Engine")
    parser.add_argument("--dist", required=True, help="каталог с ассетами релиза")
    parser.add_argument("--version", required=True, help="версия без ведущего v, например 0.2-preview.11")
    parser.add_argument("--tag", required=True, help="тег релиза, например v0.2-preview.11")
    parser.add_argument("--repo", default="Dzirt089/NardyEngine", help="владелец/репозиторий GitHub")
    parser.add_argument("--commit", default="", help="SHA коммита релиза")
    parser.add_argument("--out", required=True, help="куда записать update.json")
    return parser.parse_args()


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def main() -> int:
    args = parse_args()
    dist = Path(args.dist)
    tag = args.tag.strip()
    version = args.version.strip().lstrip("v")
    if not dist.is_dir():
        raise SystemExit(f"Каталог ассетов не найден: {dist}")

    candidates = {
        "win-x64": [f"NardyEngine-Setup-{tag}.exe", f"NardyEngine-{tag}-win-x64.zip"],
        "linux-x64": [f"NardyEngine-{tag}-linux-x64.zip"],
        "osx-x64": [f"NardyEngine-{tag}-osx-x64.zip"],
        "osx-arm64": [f"NardyEngine-{tag}-osx-arm64.zip"],
        "android": [f"NardyEngine-{tag}-android.apk"],
    }
    assets: dict[str, dict[str, object]] = {}
    missing: list[str] = []
    for platform, names in candidates.items():
        found = next((dist / name for name in names if (dist / name).is_file()), None)
        if found is None:
            missing.append(f"{platform} ({', '.join(names)})")
            continue
        assets[platform] = {
            "name": found.name,
            "url": f"https://github.com/{args.repo}/releases/download/{tag}/{quote(found.name)}",
            "sha256": sha256(found),
            "size": found.stat().st_size,
        }
    if missing:
        raise SystemExit("Не найдены ассеты обновления: " + "; ".join(missing))

    manifest = {
        "version": version,
        "tag": tag,
        "publishedAt": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "commit": args.commit.strip(),
        "assets": assets,
    }
    out = Path(args.out)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"UPDATE_MANIFEST: {out} ({len(assets)} платформ, версия {version})")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
