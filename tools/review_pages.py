#!/usr/bin/env python3
"""Publish private, commentable local HTML reviews. No network listener beyond loopback."""
import argparse
import hmac
import json
import os
import re
import secrets
import subprocess
import sys
import tempfile
import threading
import time
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

BASE = Path(os.environ.get("DRYWAKE_REVIEW_HOME", Path.home() / "Library/Application Support/Drywake Reviews"))
PORT = int(os.environ.get("DRYWAKE_REVIEW_PORT", "52673"))
HOST = f"127.0.0.1:{PORT}"
URL = "http://" + HOST
SCRIPT = Path(__file__).with_name("review-pins.js")
START = "<!-- drywake-review-start -->"
END = "<!-- drywake-review-end -->"
LOCK = threading.Lock()


def write_atomic(path, text):
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(mode="w", encoding="utf-8", newline="", dir=path.parent, delete=False) as f:
        f.write(text)
        f.flush()
        os.fsync(f.fileno())
    os.replace(f.name, path)


def read(path, default):
    return json.loads(path.read_text(encoding="utf-8")) if path.exists() else default


def register(page, name=None):
    """Register a private export, preserving its review identity across regenerations."""
    page = Path(page).expanduser().resolve()
    if page.suffix.lower() not in (".htm", ".html") or not page.is_file():
        raise ValueError("Expected an exported HTML page")
    BASE.mkdir(mode=0o700, parents=True, exist_ok=True)
    with (BASE / "lock").open("a+b") as guard:
        if sys.platform == "win32":
            import msvcrt
            guard.seek(0)
            msvcrt.locking(guard.fileno(), msvcrt.LK_LOCK, 1)
        else:
            import fcntl
            fcntl.flock(guard, fcntl.LOCK_EX)
        entries = read(BASE / "pages.json", {})
        existing = next((k for k,v in entries.items() if v["file"] == str(page)), None)
        name = name or existing or re.sub("[^a-z0-9]+", "-", page.stem.lower()).strip("-")[:45] or "review"
        if not re.fullmatch(r"[a-z0-9-]{1,70}", name):
            raise ValueError("Choose a short lowercase page name")
        if existing and existing != name:
            raise ValueError("This file already has a review name")
        if name in entries and existing != name:
            name = name[:61] + "-" + secrets.token_hex(4)
        info = entries.setdefault(name, {"file":str(page), "key":secrets.token_hex(24)})
        source = page.read_bytes().decode("utf-8")
        if START in source and END in source:
            left, tail = source.split(START, 1)
            source = left + tail.split(END, 1)[1]
        widget = (START + '<script data-page="' + name + '" data-server="' + URL +
                  '" data-key="' + info["key"] + '">\n' + SCRIPT.read_text() + '\n</script>' + END)
        # Use the original character indices even when case folding changes Unicode length.
        closes = list(re.finditer(r'</body\s*>', source, re.IGNORECASE))
        pos = closes[-1].start() if closes else -1
        if pos < 0:
            pos = len(source)
        rendered = source[:pos] + widget + source[pos:]
        if page.read_bytes() != rendered.encode("utf-8"):
            write_atomic(page, rendered)
        write_atomic(BASE / "pages.json", json.dumps(entries, indent=2))
    return URL + "/" + name


def sidecar(info):
    return Path(info["file"]).with_suffix(".comments.json")


def validate(note):
    if not isinstance(note,dict) or not isinstance(note.get("id"),str) or not re.fullmatch(r"[a-z0-9-]{8,70}",note["id"]):
        raise ValueError("Invalid note identity")
    for field in ("text","section","title","quote","anchor","selector","created","updated","topic","state"):
        if not isinstance(note.get(field), str) or len(note[field]) > (8000 if field=="text" else 1000):
            raise ValueError("Invalid field " + field)
    if not isinstance(note.get("passage", ""), str) or len(note.get("passage", "")) > 1000:
        raise ValueError("Invalid passage")
    if not note["text"].strip() or note["state"] not in ("open","resolved"):
        raise ValueError("Missing note text or state")
    for field in ("x","y","pageX","pageY"):
        if type(note.get(field)) not in (int,float) or not 0 <= note[field] <= 1:
            raise ValueError("Invalid pin coordinates")
    if type(note.get("rev")) is not int or note["rev"] < 0:
        raise ValueError("Invalid revision")


def empty(name):
    return {"page":name,"notes":[]}


def read_notes(info, name):
    doc = read(sidecar(info), empty(name))
    if not isinstance(doc, dict) or doc.get("page") != name or not isinstance(doc.get("notes"), list):
        raise ValueError("Invalid review document")
    seen = set()
    for note in doc["notes"]:
        validate(note)
        if note["rev"] == 0 or note["id"] in seen:
            raise ValueError("Invalid stored revision or duplicate identity")
        seen.add(note["id"])
    return doc


def save(info,name,note):
    validate(note)
    path = sidecar(info)
    with LOCK:
        doc = read_notes(info, name)
        notes = doc["notes"]
        i = next((i for i,n in enumerate(notes) if n["id"] == note["id"]), len(notes))
        rev = notes[i]["rev"] if i < len(notes) else 0
        if rev != note["rev"]:
            if i < len(notes) and notes[i] == dict(note,rev=rev):
                return doc
            return None
        notes[i:i+1] = [dict(note,rev=rev+1)]
        write_atomic(path, json.dumps(doc, indent=2, ensure_ascii=False) + "\n")
        return doc


class Review(BaseHTTPRequestHandler):
    def log_message(self,*args):
        pass

    def reply(self, code, data, mime="application/json"):
        content = data if isinstance(data,bytes) else json.dumps(data, ensure_ascii=False).encode()
        self.send_response(code)
        self.send_header("Content-Type",mime+"; charset=utf-8")
        self.send_header("Content-Length",str(len(content)))
        self.send_header("Cache-Control","no-store")
        self.send_header("Referrer-Policy","no-referrer")
        self.send_header("X-Content-Type-Options","nosniff")
        self.send_header("X-Frame-Options","DENY")
        if self.headers.get("Origin") == "null":
            self.send_header("Access-Control-Allow-Origin","null")
            self.send_header("Access-Control-Allow-Headers","Content-Type, X-Drywake-Review")
            self.send_header("Access-Control-Allow-Methods","POST, OPTIONS")
        self.end_headers()
        self.wfile.write(content)

    def handle_request(self):
        origin = self.headers.get("Origin")
        if self.headers.get("Host") != HOST or origin not in (None, URL, "null"):
            return self.reply(403,{})
        if self.path == "/_health" and self.command == "GET":
            return self.reply(200,{"app":"drywake-reviews-v1"})
        route = re.fullmatch(r"/([a-z0-9-]{1,70})(/notes)?",self.path)
        info = read(BASE/"pages.json",{}).get(route[1]) if route else None
        if not info:
            return self.reply(404,{})
        if not route[2] and self.command == "GET" and origin != "null":
            return self.reply(200,Path(info["file"]).read_bytes(),"text/html")
        if route[2] and self.command == "OPTIONS":
            return self.reply(200,{})
        if (not route[2] or self.command != "POST" or not origin
                or not hmac.compare_digest(self.headers.get("X-Drywake-Review",""),info["key"])
                or self.headers.get_content_type() != "application/json"):
            return self.reply(403,{})
        size = int(self.headers.get("Content-Length","0"))
        if not 0 < size <= 65536:
            return self.reply(413,{})
        body = json.loads(self.rfile.read(size))
        if body == {"read":True}:
            return self.reply(200,read_notes(info, route[1]))
        doc = save(info,route[1],body)
        return self.reply(409,{"conflict":True}) if doc is None else self.reply(200,doc)

    def do_GET(self):
        self.connection.settimeout(8)
        try:
            self.handle_request()
        except (KeyError,ValueError,TypeError,UnicodeError):
            self.reply(400,{})
        except OSError:
            self.reply(503,{})
    do_OPTIONS = do_POST = do_GET


def running():
    try:
        with urllib.request.urlopen(URL+"/_health",timeout=.5) as r:
            return json.load(r).get("app") == "drywake-reviews-v1"
    except (OSError,ValueError):
        return False


def start():
    if running():
        return
    BASE.mkdir(mode=0o700,parents=True,exist_ok=True)
    with (BASE/"review.log").open("ab") as log:
        child = subprocess.Popen([sys.executable,str(Path(__file__).resolve()),"serve"],
                                 cwd=BASE, start_new_session=True,stdin=subprocess.DEVNULL,stdout=log,stderr=log)
    for _ in range(30):
        if running():
            return
        if child.poll() is not None:
            break
        time.sleep(.05)
    raise RuntimeError("Review listener unavailable. See " + str(BASE/"review.log"))


def publish(path, name=None, *, standalone=True):
    address = register(path,name)
    start()
    print(address if standalone else Path(path).resolve().as_uri())


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("action",choices=("publish","serve","start","notes","list"))
    cli.add_argument("files",nargs="*",type=Path)
    cli.add_argument("--name")
    args = cli.parse_args()
    if args.action == "serve":
        ThreadingHTTPServer(("127.0.0.1",PORT),Review).serve_forever()
    elif args.action == "start":
        start()
    elif args.action == "publish":
        if not args.files or (args.name and len(args.files)!=1):
            cli.error("Supply HTML paths, with --name only for a single page")
        for path in args.files:
            publish(path,args.name)
    else:
        for name,info in read(BASE/"pages.json",{}).items():
            if args.files and name not in [str(a) for a in args.files]:
                continue
            if args.action == "list":
                print(URL+"/"+name,info["file"])
            else:
                for note in read_notes(info, name)["notes"]:
                    print(json.dumps(dict(page=name,**note),ensure_ascii=False))


if __name__ == "__main__":
    main()
