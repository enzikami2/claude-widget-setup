"""One small file that tells the screen what Claude is doing: idle, thinking or talking."""
import json, os, time
from pathlib import Path
FILE = Path(__file__).resolve().parent / "state.json"

def show(mode, **more):
    tmp = FILE.with_suffix(f".{os.getpid()}.tmp")
    try:
        tmp.write_text(json.dumps({"mode": mode, "at": time.time(), **more}), encoding="utf-8")
        for _ in range(5):
            try:
                os.replace(tmp, FILE); return
            except OSError:
                time.sleep(.01)     # the screen is reading it this instant
        tmp.unlink(missing_ok=True)
    except OSError:
        pass                        # the screen must never break the voice
