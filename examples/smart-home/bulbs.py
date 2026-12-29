"""Wi-Fi bulbs from the Smart Life or Tuya Smart app, over the home network.

First get each bulb's key with TinyTuya's own wizard (https://github.com/jasonacox/tinytuya), and put its devices.json in the key folder.

  bulbs.py list
  bulbs.py "living room" on | off | 0-100       part of a name, or all
  bulbs.py all white 0-100                      0 is warm, 100 is cool

Made for bulbs whose settings are numbered 20 to 23, as most newer ones are. Older bulbs number them from 1.
"""
import contextlib, io, json, sys, time
from concurrent.futures import ThreadPoolExecutor
import tinytuya
from common import KEYS, done
PLACE = KEYS / "bulbs-place.json"

def load(look=False):
    known = json.loads((KEYS / "devices.json").read_text(encoding="utf-8"))
    place = json.loads(PLACE.read_text()) if PLACE.exists() else {}
    if look or any(b["id"] not in place for b in known):        # remembered afterwards, because looking takes 8 seconds
        with contextlib.redirect_stdout(io.StringIO()): scan = tinytuya.deviceScan(False, 8, poll=False, byID=True)
        place.update({i: [s["ip"], s.get("version") or "3.3"] for i, s in scan.items() if any(b["id"] == i for b in known)})
        PLACE.write_text(json.dumps(place))
    for b in known: b["ip"], b["version"] = place.get(b["id"], (None, "3.3"))
    return known

def talk(b):
    d = tinytuya.Device(b["id"], b["ip"], b["key"], version=float(b["version"]), connection_timeout=3); d.set_socketRetryLimit(1); return d

def read(b): return (talk(b).status() or {}).get("dps") if b["ip"] else None

def put(b, want):
    """True once the bulb itself says it has the new settings."""
    if not b["ip"]: return False
    talk(b).set_multiple_values(want)
    for _ in range(4):
        s = read(b)
        if s and all(s.get(k) == v for k, v in want.items()): return True
        time.sleep(.3)
    return False

def main():
    a = sys.argv[1:] or ["list"]; bulbs = load()
    if a[0] == "list":
        for b in bulbs:
            s = read(b)
            print(b["name"], "|", "no answer" if not s or "20" not in s else f"{'on' if s['20'] else 'off'}, {s.get('22', 0) / 10:.0f}%")
        return
    pick = [b for b in bulbs if a[0].lower() == "all" or a[0].lower() in b["name"].lower()]
    if not pick or len(a) < 2: sys.exit("Which one? " + ", ".join(b["name"] for b in bulbs))
    if a[1] in ("on", "off"): want = {"20": a[1] == "on"}
    elif a[1] == "white": want = {"20": True, "21": "white", "23": max(0, min(1000, int(a[2]) * 10))}
    else:
        n = max(0, min(100, int(a[1]))); want = {"20": True, "21": "white", "22": max(10, n * 10)} if n else {"20": False}
    with ThreadPoolExecutor(8) as e: ok = list(e.map(lambda b: put(b, want), pick))
    if not all(ok):                                             # it may have a new address: look again, once
        fresh = {b["id"]: b for b in load(True)}; ok = [o or put(fresh[b["id"]], want) for b, o in zip(pick, ok)]
    for b, o in zip(pick, ok): print(b["name"], "confirmed" if o else "did NOT confirm")
    if not all(ok): sys.exit(1)
    done()

main()
