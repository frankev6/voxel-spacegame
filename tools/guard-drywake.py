#!/usr/bin/env python3
"""Run one command in a private process group. See docs/08-tools.md for background use."""
import argparse
import math
import os
from pathlib import Path
import re
import shlex
import signal
import stat
import subprocess
import sys
import time


FATAL = re.compile(rb'(?im)^[ \t]*(?:(?:unhandled )?[\w.]*exception:|fatal error\b|'
                   rb'crash!!!|assertion failed\b|shader error in |.*?\berror CS\d{4}:)')
# These exact messages are asserted with LogAssert.Expect in EditMode.
# The NUnit process and fresh XML still have to pass, including those assertions.
EXPECTED = re.compile(rb'(?:ArgumentException: bad slot|InvalidOperationException: (?:boom|'
                      rb'capture failure for the test|context capture failure: '
                      rb'(?:session preparation|session metadata|slot thumbnail|session thumbnails)))')
POLL = 0.25


class Watch:
    """Follow new log bytes through truncation and rotation, or track directory changes."""

    def __init__(self, path, edit_tests=False):
        self.edit_tests = edit_tests
        self.path = path
        self.version = None
        self.offset = 0
        self.tail = b''
        self.check(initial=True)

    def check(self, initial=False):
        try:
            info = self.path.stat()
            version = info.st_ino, info.st_size, info.st_mtime_ns
            if self.version == version:
                return False
            old = self.version
            self.version = version
            if stat.S_ISDIR(info.st_mode):
                return True
            if not stat.S_ISREG(info.st_mode):
                raise ValueError(f'Expected log or directory: {self.path}')
            with self.path.open('rb') as stream:
                # A batch may replace the previous log between two samples.
                if initial:
                    self.offset = info.st_size
                elif old is None or old[0] != info.st_ino or info.st_size <= self.offset:
                    self.offset = 0
                elif self.tail:
                    stream.seek(self.offset - len(self.tail))
                    if stream.read(len(self.tail)) != self.tail:
                        self.offset = 0
                stream.seek(max(0, self.offset - 256))
                data = stream.read(info.st_size - stream.tell())
                # Keep an incomplete line for exceptions split across writes.
                start = self.offset - min(self.offset, 256)
                if not initial:
                    for match in FATAL.finditer(data):
                        if self.edit_tests and EXPECTED.fullmatch(data[match.start():].split(b'\n', 1)[0].strip()):
                            continue
                        if start + match.end() > self.offset:
                            raise ValueError(f'{self.path}: {match[0][:160].decode(errors="replace")}')
                self.offset = stream.tell()
                self.tail = data[-256:]
            return True
        except FileNotFoundError:
            self.version = None
            self.offset = 0
            self.tail = b''
            return False


def cleanup(proc):
    # The wrapper may have exited while its batch Editor is still running.
    try:
        os.killpg(proc.pid, signal.SIGTERM)
        until = time.monotonic() + 4
        while time.monotonic() < until:
            proc.poll()
            try:
                os.killpg(proc.pid, 0)
            except PermissionError:
                # macOS can refuse the existence probe while the last member exits.
                # Treat it as still live and poll again. Never ignore a refused signal.
                pass
            time.sleep(0.1)
        os.killpg(proc.pid, signal.SIGKILL)
    except ProcessLookupError:
        pass
    proc.wait()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--log', type=Path, required=True, help='new combined output log')
    parser.add_argument('--watch', type=Path, action='append', default=[],
                        help='also check a text log for errors, or a capture directory for progress')
    parser.add_argument('--timeout', type=float, default=300, help='wall clock limit in seconds')
    parser.add_argument('--stall', type=float, default=120, help='seconds without output or progress')
    parser.add_argument('command', nargs=argparse.REMAINDER)
    args = parser.parse_args()
    command = args.command[1:] if args.command[:1] == ['--'] else args.command
    if not command or not all(math.isfinite(v) and v > 0 for v in (args.stall, args.timeout)):
        parser.error('Supply positive limits and a command after --')
    args.log.parent.mkdir(parents=True, exist_ok=True)
    try:
        output = args.log.open('xb', buffering=0)
    except OSError as error:
        parser.error(str(error))
    stopped = 0

    def cancel(signum, frame):
        nonlocal stopped
        stopped = signum

    for sig in (signal.SIGINT, signal.SIGHUP, signal.SIGTERM):
        signal.signal(sig, cancel)

    with output:
        print(f'Guard log: {args.log}', flush=True)
        output.write(f'Running {shlex.join(command)}\n'.encode())
        start = progress = time.monotonic()
        proc = None
        try:
            edit = Path(command[0]).name == 'test.sh' and command[1:2] == ['editmode']
            watches = [Watch(path, edit and path.name == 'test-editmode.log')
                       for path in [args.log, *args.watch]]
            proc = subprocess.Popen(command, stdin=subprocess.DEVNULL, stdout=output,
                                    stderr=subprocess.STDOUT, start_new_session=True)
            while True:
                code = proc.poll()
                for watch in watches:
                    if watch.check():
                        progress = time.monotonic()
                now = time.monotonic()
                if stopped:
                    code, reason = 128 + stopped, f'cancelled by signal {stopped}'
                elif now - start >= args.timeout:
                    code, reason = 124, 'deadline exceeded'
                elif code is not None:
                    code, reason = (128 - code if code < 0 else code), 'command exited'
                elif now - progress >= args.stall:
                    code, reason = 124, 'no progress'
                else:
                    time.sleep(POLL)
                    continue
                break
        except (OSError, ValueError) as error:
            code, reason = 1, str(error)
        finally:
            if proc:
                cleanup(proc)
        result = f'Guard exit {code} after {time.monotonic() - start:.1f}s — {reason}'
        output.write(f'\n{result}\n'.encode())
        print(result)
        return code


if __name__ == '__main__':
    sys.exit(main())
