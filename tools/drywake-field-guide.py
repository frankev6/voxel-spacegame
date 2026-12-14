#!/usr/bin/env python3
"""Refresh the WLD-029 task index, validate links and optionally export one offline HTML file."""
import argparse
import base64
import html
import json
import mimetypes
import re
import shutil
import subprocess
import tempfile
from pathlib import Path

from docs_model import expand_deps, load_ledger_rows, load_specs, task_index

ROOT = Path(__file__).resolve().parents[1]
GUIDE = ROOT / "docs/design/wasteland/field-guide"
AREAS = "RIG DVR HAUL HOME DUO KEEP PROG CIV RAID WILD TIDE UXD MATE".split()


def index():
    specs = load_specs()
    by_num = {s.num: s for s in specs}
    tasks = task_index(specs)
    rows, _ = load_ledger_rows()
    cards = {}
    for area in AREAS:
        for key in sorted(k for k in tasks if k.startswith(area + "-")):
            task, = tasks[key]
            row = rows[key]
            deps = sorted(expand_deps(task, by_num, tasks))
            ready = row["Status"] == "todo" and all(rows[k]["Status"] == "done" for k in deps)
            if row["Title"] != task.title or (row["Status"] == "todo" and (row["Ready"] == "yes") != ready):
                raise SystemExit(f"Stale ledger for {key}. Run tools/ledger-sync.py first.")
            cards[key] = dict(title=task.title, spec=task.spec[5:], tier=task.tier, deps=deps, ready=ready,
                              status=row["Status"], accept=task.fields["Acceptance criteria"])
    return cards


def validate(page, cards):
    references = re.findall(r"'([A-Z]+-\d{3})'", page)
    missing = set(references) - set(cards)
    areas = {c.split("-")[0] for c in references}
    if missing or set(AREAS) - areas:
        raise SystemExit(f"Unresolved cards {missing} or uncovered areas {set(AREAS) - areas}")
    counts = {}
    for key in ("RIG-003", "HAUL-007", "KEEP-004", "RAID-005", "PROG-007"):
        stack, seen = [key], set()
        while stack:
            current = stack.pop()
            if current in cards and current not in seen:
                seen.add(current)
                stack.extend(cards[current]["deps"])
        counts[key] = len(seen)
    print(f"{len(areas)} areas, {len(cards)} tasks, {sum(c['ready'] for c in cards.values())} ready", counts)


def data_uri(path):
    content = path.read_bytes()
    if content.startswith(b"version https://git-lfs"):
        raise SystemExit(f"Missing LFS content for {path.name}")
    mime = mimetypes.guess_type(path.name)[0] or "application/octet-stream"
    return "data:" + mime + ";base64," + base64.b64encode(content).decode("ascii")


def export(page, script, output, clip):
    if output.resolve() == GUIDE / "index.html":
        raise SystemExit("Choose a destination outside the source page.")
    if clip:
        if clip.suffix.lower() != ".mp4" or not clip.stat().st_size:
            raise SystemExit("Use the checked WLD-029 exchange MP4.")
        player = ('<video controls playsinline preload="metadata" src="'
                  + data_uri(clip) + '"></video><figcaption>Unity player · WLD-029 / Uncut seat exchange · '
                  'Keel to Needle / 30 fps · silent</figcaption>')
        page = re.sub(r"<!-- exchange -->.*?<!-- /exchange -->", lambda _: player, page, flags=re.S)
    fonts = ROOT / "Assets/Game/UI/Theme/Fonts"
    ofl = "".join("<pre>" + html.escape((fonts / name / "OFL.txt").read_text()) + "</pre>"
                  for name in ("Inter", "JetBrainsMono"))
    page = re.sub(r'(<div id="licenses">).*?</div>', lambda m: m[1] + ofl + "</div>", page)
    page = page.replace('<script src="ledger.js"></script>', "<script>" + script + "</script>")
    with tempfile.TemporaryDirectory() as d:
        for rel in set(re.findall(r"""['"](\.\./[^'"]+\.(?:ttf|png|jpg))['"]""", page)):
            asset = (GUIDE / rel).resolve()
            if ROOT not in asset.parents:
                raise SystemExit("Unexpected asset path")
            if asset.suffix == ".png" and shutil.which("sips"):
                dest = Path(d) / (asset.stem + ".jpg")
                subprocess.run(["sips", "-Z", "1550", "-s", "format", "jpeg", "-s", "formatOptions",
                                "89", str(asset), "--out", str(dest)], check=True, stdout=subprocess.DEVNULL)
                asset = dest
            page = page.replace(rel, data_uri(asset))
    if re.search(r"""(?:src=|href=|url\()['"]\.\.""", page):
        raise SystemExit("Offline package still references a local resource.")
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(page)
    print(output.name, output.stat().st_size, "bytes")


def main():
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--refresh", action="store_true", help="Write ledger.js from the current spec and ledger.")
    args.add_argument("--output", type=Path, help="Export the offline copy.")
    args.add_argument("--exchange", type=Path, help="Embed the WLD-029 exchange clip in the offline copy.")
    opt = args.parse_args()
    cards = index()
    page = (GUIDE / "index.html").read_text()
    validate(page, cards)
    script = ("// Generated by tools/drywake-field-guide.py --refresh\nconst ledger = "
              + json.dumps(cards, ensure_ascii=False, indent=2).replace("<", r"\u003c") + ";\n")
    dest = GUIDE / "ledger.js"
    if opt.refresh:
        dest.write_text(script)
    if not dest.exists() or dest.read_text() != script:
        raise SystemExit("Task snapshot differs. Check the design text and run with --refresh to update it.")
    if opt.output:
        export(page, script, opt.output, opt.exchange)


if __name__ == "__main__":
    main()
