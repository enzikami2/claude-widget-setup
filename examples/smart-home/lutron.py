"""Lutron Caseta dimmers and switches, through their Smart Bridge, over the home network.

  lutron.py pair 192.168.1.60       once: then press the small black button on the back of the bridge
  lutron.py list
  lutron.py set "kitchen" 0-100     part of a name is enough, if only one light matches
"""
import asyncio, contextlib, sys, tempfile, time
from pathlib import Path
from pylutron_caseta import _LEAP_DEVICE_TYPES, pairing
from pylutron_caseta.smartbridge import Smartbridge
from common import KEYS, done

LIGHTS = set(_LEAP_DEVICE_TYPES["light"]) | set(_LEAP_DEVICE_TYPES["switch"])

@contextlib.asynccontextmanager
async def closed_files(*contents):
    """Windows won't let a file be read while it is still open for writing, so close each one first."""
    with tempfile.TemporaryDirectory() as d:
        paths = []
        for i, c in enumerate(contents):
            p = Path(d) / str(i); p.write_bytes(c); paths.append(str(p))
        yield tuple(paths)
pairing._temp_files = closed_files          # pairing fails on Windows without this (pylutron-caseta 0.30.1)

async def pair(ip):
    end = time.time() + 300
    while time.time() < end:
        try:
            got = await pairing.async_pair(ip, lambda: print("Press the button on the bridge now.", flush=True)); break
        except Exception as e:
            print("Not yet:", type(e).__name__); await asyncio.sleep(2)
    else: sys.exit("Gave up waiting.")
    for name, part in (("bridge.crt", "ca"), ("pc.crt", "cert"), ("pc.key", "key")): (KEYS / name).write_text(got[part])
    (KEYS / "bridge.txt").write_text(ip); print("Paired!")

async def main():
    do, *rest = sys.argv[1:] or ["list"]
    if do == "pair": return await pair(rest[0])
    bridge = Smartbridge.create_tls((KEYS / "bridge.txt").read_text().strip(), str(KEYS / "pc.key"), str(KEYS / "pc.crt"), str(KEYS / "bridge.crt"))
    await asyncio.wait_for(bridge.connect(), 15)
    try:
        lights = [x for x in bridge.get_devices().values() if x["type"] in LIGHTS]
        nice = lambda x: x["name"].lower().replace("_", " ")
        if do == "list":
            for x in lights: print(nice(x), "|", x["current_state"], "percent")
            return
        want, level = rest[0].lower(), int(rest[1])
        found = [x for x in lights if nice(x) == want] or [x for x in lights if want in nice(x)]
        if len(found) != 1 or not 0 <= level <= 100: sys.exit("Which one? " + ", ".join(map(nice, found or lights)))
        me = found[0]["device_id"]; await bridge.set_value(me, level)
        for _ in range(40):                 # wait for the bridge to confirm
            if bridge.get_device_by_id(me)["current_state"] == level: break
            await asyncio.sleep(.1)
        else: sys.exit("The bridge did not confirm it.")
        done(); print(nice(found[0]), "is now at", level, "percent")
    finally:
        await bridge.close()

asyncio.run(main())
