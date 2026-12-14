"""Exercise real review requests without launching a persistent listener."""
import contextlib
import importlib.util
import io
import json
import os
import tempfile
import threading
import unittest
from concurrent.futures import ThreadPoolExecutor
from http.client import HTTPConnection
from pathlib import Path
from unittest.mock import patch


SPEC = importlib.util.spec_from_file_location(
    "review_pages", Path(__file__).resolve().parents[1] / "review_pages.py")
review = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(review)


def pin(**changes):
    note = dict(id="pin-0001", text="Try a shorter stop →", section="Controls",
                title="Design", topic="Braking", quote="Slow down.", anchor="controls",
                selector="#controls p", state="open", rev=0, x=.25, y=.6, pageX=0, pageY=1,
                created="2026-12-14T00:00:00Z", updated="2026-12-14T00:00:00Z")
    return {**note, **changes}


@unittest.skipUnless(os.name == "posix", "Review registration uses fcntl")
class ReviewPageTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        root = Path(directory.name)
        server = review.ThreadingHTTPServer(("127.0.0.1", 0), review.Review)
        self.addCleanup(server.server_close)
        host = "127.0.0.1:" + str(server.server_port)
        config = patch.multiple(review, BASE=root / "registry", PORT=server.server_port,
                                HOST=host, URL="http://" + host)
        config.start()
        self.addCleanup(config.stop)
        thread = threading.Thread(target=server.serve_forever, args=(.01,), daemon=True)
        thread.start()
        self.addCleanup(thread.join, 2)
        self.addCleanup(server.shutdown)

        self.page = root / "Brake Test.html"
        self.page.write_text('<body id="controls"><p>Slow down.</p></body>', encoding="utf-8")
        self.url = review.register(self.page)
        self.assertEqual(self.url, review.URL + "/brake-test")
        self.registry = review.BASE / "pages.json"
        self.key = json.loads(self.registry.read_text())["brake-test"]["key"]
        self.sidecar = self.page.with_suffix(".comments.json")

    def request(self, body=None, *, path="/brake-test/notes", method="POST", headers=None):
        fields = {"Content-Type": "application/json", "Origin": review.URL,
                  "X-Drywake-Review": self.key}
        fields.update(headers or {})
        fields = {k: v for k, v in fields.items() if v is not None}
        with contextlib.closing(HTTPConnection("127.0.0.1", review.PORT, timeout=3)) as client:
            client.request(method, path, None if body is None else json.dumps(body), fields)
            response = client.getresponse()
            data = response.read()
            if response.headers.get_content_type() == "application/json":
                data = json.loads(data)
            return response.status, data, response.headers

    def test_republish_preserves_widget_identity_and_notes(self):
        original, registry = self.page.read_bytes(), self.registry.read_bytes()
        self.assertEqual(self.request(pin())[0], 200)
        output = io.StringIO()
        with patch.object(review.subprocess, "Popen") as launch, contextlib.redirect_stdout(output):
            review.publish(self.page, "brake-test")
            review.publish(self.page)
        launch.assert_not_called()
        self.assertEqual(output.getvalue().splitlines(), [self.url, self.url])
        self.assertEqual(self.registry.read_bytes(), registry)
        self.assertEqual(self.page.read_bytes(), original)
        self.assertEqual(original.count(review.START.encode()), 1)
        self.assertIn(f'data-key="{self.key}"'.encode(), original)
        self.assertEqual(self.request(path="/brake-test", method="GET")[:2], (200, original))
        self.page.write_text("<body>Updated</body>", encoding="utf-8")
        self.assertEqual(review.register(self.page), self.url)
        self.assertIn(b"Updated", self.page.read_bytes())
        self.assertEqual(self.registry.read_bytes(), registry)
        self.assertEqual(self.request({"read": True})[1]["notes"], [pin(rev=1)])

    def test_local_page_and_file_origin_can_share_one_note(self):
        status, body, _ = self.request({"read": True})
        self.assertEqual((status, body), (200, {"page": "brake-test", "notes": []}))
        self.assertFalse(self.sidecar.exists())
        origin = {"Origin": "null"}
        status, _, headers = self.request(method="OPTIONS", headers=origin)
        self.assertEqual(status, 200)
        self.assertIn("X-Drywake-Review", headers["Access-Control-Allow-Headers"])
        status, body, headers = self.request(pin(), headers=origin)
        self.assertEqual(status, 200)
        self.assertEqual(headers["Access-Control-Allow-Origin"], "null")
        expected = {"page": "brake-test", "notes": [pin(rev=1)]}
        self.assertEqual(body, expected)
        self.assertEqual(self.request({"read": True})[:2], (200, expected))
        self.assertEqual(json.loads(self.sidecar.read_text(encoding="utf-8")), expected)

    def test_invalid_request_does_not_reveal_or_replace_notes(self):
        second = self.page.with_name("Other.html")
        second.write_text("<body>Other</body>", encoding="utf-8")
        review.register(second)
        other_key = json.loads(self.registry.read_text())["other"]["key"]
        self.assertEqual(self.request(pin())[0], 200)
        before = self.sidecar.read_bytes()
        for headers in ({"Origin": "https://example.invalid"}, {"Origin": None},
                        {"X-Drywake-Review": other_key}, {"X-Drywake-Review": None},
                        {"Origin": "null", "X-Drywake-Review": other_key},
                        {"Host": "example.invalid"}, {"Content-Type": "text/plain"}):
            for body in ({"read": True}, pin(rev=1, text="Replacement")):
                with self.subTest(headers=headers, body=body):
                    self.assertEqual(self.request(body, headers=headers)[:2], (403, {}))
                    self.assertEqual(self.sidecar.read_bytes(), before)

    def test_rapid_retries_and_competing_edits(self):
        with ThreadPoolExecutor(max_workers=4) as pool:
            for status, body, _ in pool.map(self.request, [pin()] * 4):
                self.assertEqual(status, 200)
                self.assertEqual(body["notes"], [pin(rev=1)])
            edits = [pin(rev=1, text="Updated"), pin(rev=1, state="resolved")]
            responses = list(pool.map(self.request, edits))
        statuses = [r[0] for r in responses]
        self.assertCountEqual(statuses, [200, 409])
        self.assertEqual(responses[statuses.index(409)][1], {"conflict": True})
        winner = edits[statuses.index(200)]
        expected = [dict(winner, rev=2)]
        self.assertEqual(self.request(winner)[1]["notes"], expected)
        self.assertEqual(self.request(pin())[0], 409)
        self.assertEqual(self.request({"read": True})[1]["notes"], expected)

    def test_corrupt_sidecar_blocks_reads_and_writes_without_destroying_it(self):
        def stored(*notes):
            return json.dumps({"page": "brake-test", "notes": notes}).encode()

        for data in (b'{"page":', b'[]', b'{"page":"other","notes":[]}',
                     b'{"page":"brake-test","notes":null}', stored(pin()),
                     stored(pin(rev=1), pin(rev=2)), stored(pin(rev=1, x=-1))):
            self.sidecar.write_bytes(data)
            for body in ({"read": True}, pin()):
                with self.subTest(data=data, body=body):
                    status, _, _ = self.request(body)
                    self.assertIn(status, (400, 503))
                    self.assertEqual(self.sidecar.read_bytes(), data)

    def test_coordinates_must_be_numeric_fractions(self):
        for field in ("x", "y", "pageX", "pageY"):
            for value in (-.01, 1.01, True, None, ".5"):
                with self.subTest(field=field, value=value):
                    self.assertEqual(self.request(pin(**{field: value}))[0], 400)
                    self.assertFalse(self.sidecar.exists())
