#!/usr/bin/env python3
"""Check the mechanics review and optionally export a single offline HTML file."""
import argparse
import base64
import html
import mimetypes
import re
from review_pages import publish
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GUIDE = ROOT / "docs/design/wasteland/field-guide"
IMAGES = GUIDE / "img"


def validate(page):
    excluded = re.search(r"\b(playground|belfry|switchyard|bells?|keel|needle|vandal|forge|undertow|saltbed|breakwater|chorus|cistern|choir|(?-i:Ballast))\b",
                         page, re.IGNORECASE)
    if excluded:
        raise SystemExit(f"Remove test content from the review near {excluded[0]!r}")
    ids = re.findall(r'\bid="([^"]+)"', page)
    links = set(re.findall(r"""href=['"]#([^'"]+)['"]""", page))
    if len(set(ids)) != len(ids) or links - set(ids):
        raise SystemExit(f"Duplicate IDs or broken links {links - set(ids)}")
    if 'data-key=' in page or 'ledger.js' in page:
        raise SystemExit("Keep the review key and the implementation backlog out of this page.")
    images = set(re.findall(r'<img src="([^"]+)"', page))
    for rel in images:
        item = (GUIDE / rel).resolve()
        if item.parent != IMAGES or not item.is_file() or item.suffix.lower() not in {".jpg", ".png", ".webp"}:
            raise SystemExit(f"Missing or unexpected illustration {rel}")
    stalls = re.findall(r'data-stall="([a-z0-9-]+)"', page)
    motion = re.findall(r'<img src="img/([a-z0-9-]+)\.webp" alt="" data-tiles="([^"]+)" id="atlas-\1"', page)
    if sorted(stalls) != sorted(name for name, _ in motion):
        raise SystemExit("Each counter needs its own walk atlas.")
    for name, mask in motion:
        frames = base64.b64decode(mask, validate=True)
        if len(frames) != 25*72 or any(frames[12*72:13*72]) or not any(frames[:72]) or not any(frames[-72:]):
            raise SystemExit(f"Check the walk positions for {name}.")
    print(f"{len(links)} local targets and {len(images)} illustrations.")
    return images


def data_uri(path):
    content = path.read_bytes()
    if content.startswith(b"version https://git-lfs"):
        raise SystemExit(f"Missing LFS content for {path.name}")
    mime = "image/webp" if path.suffix == ".webp" else mimetypes.guess_type(path.name)[0] or "application/octet-stream"
    return "data:" + mime + ";base64," + base64.b64encode(content).decode("ascii")


def export(page, images, output):
    if output.resolve() == GUIDE / "index.html":
        raise SystemExit("Choose a destination outside the source page.")
    fonts = ROOT / "Assets/Game/UI/Theme/Fonts"
    ofl = "".join("<pre>" + html.escape((fonts / name / "OFL.txt").read_text()) + "</pre>"
                  for name in ("Inter", "JetBrainsMono"))
    page = re.sub(r'(<div id="licenses">).*?</div>', lambda m: m[1] + ofl + "</div>", page)
    for rel in images:
        page = page.replace(f'src="{rel}"', f'src="{data_uri(GUIDE / rel)}"')
    for rel in set(re.findall(r"""['"](\.\./[^'"]+\.ttf)['"]""", page)):
        asset = (GUIDE / rel).resolve()
        if fonts not in asset.parents:
            raise SystemExit("Unexpected font path")
        page = page.replace(rel, data_uri(asset))
    if re.search(r"""(?:src=|href=|url\()['"](?!data:|#)""", page):
        raise SystemExit("Offline package still references a local resource.")
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(page, encoding="utf-8")
    print(output.name, output.stat().st_size, "bytes")


def main():
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--output", type=Path, help="Export the offline copy.")
    args.add_argument("--portable", action="store_true", help="Omit the private Mac review link for sharing.")
    opt = args.parse_args()
    page = (GUIDE / "index.html").read_text(encoding="utf-8")
    images = validate(page)
    if opt.output:
        export(page, images, opt.output)
        if not opt.portable:
            publish(opt.output, "guide")


if __name__ == "__main__":
    main()
