"""Shows real progress on the widget.
  progress.py 12 94              12 of 94 done
  progress.py watch FOLDER 94    counts the files in a folder (a render) until all 94 are there
  progress.py clear"""
import json, os, sys, time
from pathlib import Path
F = Path(__file__).resolve().parent / "progress.json"
def put(done, total):
    tmp = F.with_suffix(".tmp"); tmp.write_text(json.dumps({"part": done / max(1, total), "at": time.time()}))
    for _ in range(5):
        try: os.replace(tmp, F); return
        except OSError: time.sleep(.02)
a = sys.argv[1:]
if a[0] == "clear": F.unlink(missing_ok=True)
elif a[0] == "watch":
    old, moved = -1, time.time()
    while True:
        n = sum(1 for x in os.scandir(a[1]) if x.is_file()) if os.path.isdir(a[1]) else 0
        if n != old: put(n, int(a[2])); old, moved = n, time.time()
        if n >= int(a[2]) or time.time() - moved > 900: break
        time.sleep(1)
else: put(float(a[0]), float(a[1]))
