"""A TV with Google TV or Android TV, over the home network.

  tv.py pair 192.168.1.50       once: a code appears on the TV, and you type it here yourself
  tv.py status | on | off | mute
  tv.py volume 0-100
  tv.py open youtube | netflix | prime | disney
  tv.py netflix 80057281        a show, by the number in its netflix.com/title address
  tv.py key home | back | up | down | left | right | ok | play | pause | rewind | forward
"""
import asyncio, sys
from androidtvremote2 import AndroidTVRemote, CannotConnect, ConnectionClosed, InvalidAuth
from common import KEYS, done

APPS = {"youtube": "https://www.youtube.com", "netflix": "https://www.netflix.com/title", "prime": "https://app.primevideo.com", "disney": "https://www.disneyplus.com"}
BUTTONS = {"home": "HOME", "back": "BACK", "up": "DPAD_UP", "down": "DPAD_DOWN", "left": "DPAD_LEFT", "right": "DPAD_RIGHT", "ok": "DPAD_CENTER",
           "play": "MEDIA_PLAY", "pause": "MEDIA_PAUSE", "rewind": "MEDIA_REWIND", "forward": "MEDIA_FAST_FORWARD"}

def remote(ip): return AndroidTVRemote("Claude", str(KEYS / "tv.crt"), str(KEYS / "tv.key"), ip)

async def pair(ip):
    tv = remote(ip)
    await tv.async_generate_cert_if_missing()
    while True:
        try:
            await tv.async_start_pairing()
        except (CannotConnect, ConnectionClosed) as e:
            await asyncio.to_thread(input, f"The TV didn't answer ({e}). Turn it on, then press Enter... "); continue
        code = await asyncio.to_thread(input, "Type the code from the TV: ")
        try:
            await tv.async_finish_pairing(code.strip()); break
        except (InvalidAuth, ConnectionClosed, ValueError):
            print("That code didn't work. Here comes a new one.")
    (KEYS / "tv.txt").write_text(ip); print("Paired!")

async def main():
    do, *rest = sys.argv[1:] or ["status"]
    if do == "pair": return await pair(rest[0])
    tv = remote((KEYS / "tv.txt").read_text().strip())
    await asyncio.wait_for(tv.async_connect(), 12); await asyncio.sleep(.6)

    async def until(ok):                # wait for the TV itself to say it happened
        for _ in range(80):
            if ok(): return done()
            await asyncio.sleep(.1)
        sys.exit("The TV did not confirm it.")
    try:
        if do in ("on", "off"):
            if tv.is_on != (do == "on"): tv.send_key_command("POWER")
            await until(lambda: tv.is_on == (do == "on"))
        elif do == "volume":
            top = tv.volume_info["max"]; goal = round(max(0, min(100, int(rest[0]))) / 100 * top)
            for _ in range(top):
                now = tv.volume_info["level"]
                if now == goal: break
                tv.send_key_command("VOLUME_UP" if now < goal else "VOLUME_DOWN"); await asyncio.sleep(.15)
            await until(lambda: tv.volume_info["level"] == goal)
        elif do == "mute": tv.send_key_command("VOLUME_MUTE"); done()
        elif do == "key": tv.send_key_command(BUTTONS[rest[0].lower()]); done()
        elif do == "open": tv.send_launch_app_command(APPS[rest[0].lower()]); done()
        elif do == "netflix":
            if not rest[0].isdigit(): sys.exit("That needs the show's Netflix number.")
            tv.send_launch_app_command(f"https://www.netflix.com/title/{rest[0]}?source=30"); done()     # without source=30, Netflix opens but ignores the show
        elif do != "status": sys.exit(__doc__)
        print("on:", tv.is_on, "| app:", tv.current_app, "| volume:", tv.volume_info)
    finally:
        tv.disconnect()

asyncio.run(main())
