"""Reads Claude Code's replies aloud with Piper. Runs on this PC only; nothing is sent anywhere.

  speak.py hook           used by Claude Code after each reply (reply arrives as JSON)
  speak.py update         used by Claude Code before each step: says the little note about what I am doing
  speak.py say "text"     say something now
  speak.py render "text" OUT_FOLDER    make the sound files without playing them (for tests)
"""
import json, os, re, sys, tempfile, threading, queue, time, uuid, wave, warnings
from pathlib import Path

from state import show

HERE = Path(__file__).resolve().parent
VOICE = HERE / "voices" / "en_GB-vctk-medium.onnx"   # or en_GB-alan-medium.onnx with WHO = None
WHO = "p232"                # auditions: 1 p226, 2 p232, 3 p243, 4 p258, 5 p273
NOW = HERE / "now.txt"      # id of the reply being spoken; changing it stops the older one
EARS = HERE / "listening.txt"  # the widget keeps this fresh while the microphone is open
OVER = HERE / "over.txt"    # exists while Claude's turn is over
ASK = HERE / "ask.txt"      # Claude has just asked something out loud: the widget listens for a moment
REPLY = HERE / "reply.txt"  # kept fresh while a reply is being spoken, so a small update never cuts it off
OFF = HERE / "off.txt"      # exists while the voice is switched off
SPEED = 0.80                # 1 is the voice's own speed, higher is faster
PITCH = 1.0                 # 1 is the voice's own pitch, higher is higher (1.06 is one piano key)


def clean(t):
    """Turn a written reply into something that sounds right out loud."""
    t = re.sub(r"```.*?(```|\Z)", "\nThere's some code on screen.\n", t, flags=re.S)
    t = re.sub(r"(?m)(^[ \t]*\|.*(\n|\Z))+", "\nThere's a table on screen.\n", t)
    t = re.sub(r"!?\[([^\]]*)\]\([^)]*\)", r"\1", t)
    t = re.sub(r"https?://\S+", "a link", t)
    t = re.sub(r"(?:[A-Za-z]:)?(?:[\\/]?[\w.~-]+[\\/])+([\w-]+\.\w{1,5})\b", r"\1", t)
    t = re.sub(r"(?m)^\s*([-*_]\s*){3,}$", "", t)
    t = re.sub(r"(?m)^\s*(#{1,6}|>|[-*+])\s+", "", t)
    t = re.sub(r"(\*\*|__|`|~~)", "", t)
    t = re.sub(r"(?<!\w)[*_](\S[^*_\n]*)[*_](?!\w)", r"\1", t)
    t = re.sub(r"\s*—\s*", ", ", t).replace("→", " to ").replace("×", " by ").replace("&", " and ")
    t = re.sub(r"[\U0001F000-\U0001FAFF\u2600-\u27BF\uFE0F]", "", t)
    out = []
    for line in t.splitlines():
        line = re.sub(r"\s+", " ", line).strip()
        if not re.search(r"\w", line):
            continue
        if line[-1] not in ".!?:;":
            line += "."
        # one piece per sentence, so speech starts quickly
        out += [s for s in re.split(r"(?<=[.!?])\s+(?=[A-Z\"'(])", line) if s]
    return out


def loudness(path):
    """How loud the voice is, 40 times a second, 0 to 1, so the screen can move with it."""
    import numpy as np
    with wave.open(str(path)) as w:
        n = max(1, w.getframerate() // 40)
        a = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(float) / 32768
    a = a[:len(a) // n * n].reshape(-1, n)
    return [round(min(1, float(x) * 3.2), 2) for x in np.sqrt((a ** 2).mean(1))]


def short(text):
    """The spoken version of an answer: how it opens, and how it closes. The rest stays on screen."""
    text = re.sub(r"```.*?(```|\Z)", "", text, flags=re.S)
    blocks = [b.strip() for b in re.split(r"\n\s*\n", text) if re.search(r"\w", b)]
    talk = [b for b in blocks if not re.match(r"\s*(#|\||[-*+]\s|\d+[.)]\s|>|!\s|`)", b) and not re.fullmatch(r"\*\*[^*\n]+\*\*:?", b)]
    if not talk:
        return text if len(text.split()) < 60 else "The answer is on screen."
    def cut(b, words):
        b = re.split(r"\n\s*(?:[-*+]|\d+[.)])\s", b)[0]          # a list under it stays on screen
        out = []
        for x in re.split(r"(?<=[.!?])(?=(?:\*\*)?\s)", b):
            if out and len(" ".join(out + [x]).split()) > words:
                break
            out.append(x)
        return "".join(out).rstrip(": ")
    if len(" ".join(blocks).split()) < 70:
        return text
    first = cut(talk[0], 55)
    if len(first.split()) < 14 and len(talk) > 2:
        first += "\n" + cut(talk[1], 40)
    return first if len(talk) == 1 else first + "\n" + cut(talk[-1], 45)


def newest_note(path, step="", tries=14):
    """The last thing Claude wrote in this turn, from the session file on this PC."""
    for _ in range(tries):
        with open(path, "rb") as f:
            f.seek(0, 2); f.seek(max(0, f.tell() - 400000)); data = f.read()
        lines = data.split(b"\n")
        if step:                        # only what was written before this step, never the answer that comes after it
            at = [i for i, x in enumerate(lines) if step.encode() in x and b'"tool_use"' in x and b'"type":"assistant"' in x.replace(b'": "', b'":"')]
            if not at:
                time.sleep(.25)         # the session file runs a moment behind: wait for this step to appear
                continue
            lines = lines[:at[0] + 1]
        for raw in reversed(lines):
            try:
                d = json.loads(raw)
            except ValueError:
                continue
            m = d.get("message") or {}
            if d.get("isSidechain") or d.get("type") not in ("assistant", "user"):
                continue
            c = m.get("content")
            if d["type"] == "user":
                if isinstance(c, str) or any(x.get("type") == "text" for x in c or []):
                    break                       # reached the person's message: nothing said yet
                continue
            # Claude Code files some of these notes as "thinking"; those that carry words are the ones shown on screen
            t = " ".join(x.get("text") or x.get("thinking") or "" for x in c or [] if x.get("type") in ("text", "thinking")).strip()
            if t:
                return d.get("uuid", ""), t
        time.sleep(.3)
    return "", ""


def update():
    info = json.loads(sys.stdin.buffer.read().decode("utf-8"))
    if not info.get("agent_id"):
        OVER.unlink(missing_ok=True)            # working again
    if info.get("agent_id") or OFF.exists() or os.environ.get("CLAUDE_CODE_ENTRYPOINT", "cli") != "cli":
        return
    who, text = newest_note(info["transcript_path"], info.get("tool_use_id") or "")
    if not who:
        return
    claims = HERE / "said"; claims.mkdir(exist_ok=True)
    for old in claims.iterdir():
        if time.time() - old.stat().st_mtime > 86400:
            old.unlink(missing_ok=True)
    try:
        open(claims / re.sub(r"\W", "", who), "x").close()       # several steps can start at once: only one of them speaks
    except FileExistsError:
        return
    speak(short(text), then="thinking", patient=False)


def fresh(file):
    try:
        return time.time() - file.stat().st_mtime < 1.5
    except OSError:
        return False


def asks(said):
    """Did it ask something at the end? A remark or two may follow the question."""
    return any(x.rstrip().endswith("?") for x in clean(short(said))[-3:])


def listening():
    return fresh(EARS)


def load():
    from piper_tts import PiperVoice, SynthesisConfig
    voice = PiperVoice.load(VOICE)
    return voice, SynthesisConfig(speaker_id=voice.config.speaker_id_map[WHO] if WHO else None, length_scale=PITCH / SPEED)


def write(file, text, voice, cfg):
    with wave.open(file, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(round(voice.config.sample_rate * PITCH))     # this raises the pitch
        voice.synthesize_wav(text, w, syn_config=cfg, set_wav_format=False)


def ready_voice():
    """The voice that is kept loaded (voice.py), or None; then it is started for next time."""
    import socket, subprocess
    try:
        c = socket.create_connection(("127.0.0.1", 8771), timeout=.3)
        c.settimeout(15)
        return c
    except OSError:
        subprocess.Popen([sys.executable, str(HERE / "voice.py")], cwd=str(HERE), creationflags=0x08000000 | 0x00000200, close_fds=True,
                         stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def make(parts, folder, put, wanted):
    warnings.simplefilter("ignore")
    line = ready_voice()
    pipe, own = line and line.makefile("rb"), None
    for i, s in enumerate(parts):
        if not wanted():
            break
        p = Path(folder) / f"{i:03}.wav"
        if pipe:
            try:
                line.sendall(json.dumps(s).encode() + b"\n")
                n = int.from_bytes(pipe.read(4), "big")
                sound = pipe.read(n)
                if not n or len(sound) != n:
                    raise OSError
                p.write_bytes(sound)
                put((p, s))
                continue
            except OSError:
                pipe = None                 # it went away: carry on alone
        own = own or load()
        write(str(p), s, *own)
        put((p, s))
    if line:
        line.close()


def speak(text, then="idle", patient=True):
    """Says it, and returns True if it got to the end. Never talks while the person is talking: a reply waits, a small update is dropped."""
    import winsound
    parts = clean(text)
    if not parts:
        show("idle")
        return True
    if fresh(REPLY):
        if not patient:
            return False                        # a small update is not worth interrupting a reply for
        began = time.time()
        while fresh(REPLY) and time.time() - began < 60:
            time.sleep(.1)
        if NOW.exists() and NOW.stat().st_mtime > began and NOW.read_text() == "stop":
            return False                        # the person spoke or typed in the meantime
    me = uuid.uuid4().hex
    NOW.write_text(me)

    def wanted():
        try:
            return NOW.read_text() == me and not OFF.exists()
        except OSError:
            return True         # file busy for a moment

    def hold():
        """Wait for the person to finish. False: don't speak after all."""
        if listening() and not patient:
            return False
        while wanted() and listening():
            time.sleep(.1)
            if not listening():
                end = time.time() + 2.5         # their message may be on its way, and then this is old news
                while wanted() and not listening() and time.time() < end:
                    time.sleep(.1)
        return wanted()

    q = queue.Queue(maxsize=4)

    def put(p):
        while wanted():
            try:
                return q.put(p, timeout=.2)
            except queue.Full:
                pass

    def work():
        try:
            make(parts, d, put, wanted)
        finally:
            put(None)

    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as d:
        th = threading.Thread(target=work, daemon=True)
        th.start()
        done = False
        while wanted():
            try:
                item = q.get(timeout=.2)
            except queue.Empty:
                continue
            if item is None:
                done = True
                break
            p, sentence = item
            if not hold():
                break
            loud = loudness(p)
            with wave.open(str(p)) as w:
                end = time.time() + w.getnframes() / w.getframerate() + .32
            length = end - time.time()
            while True:
                end = time.time() + length
                winsound.PlaySound(str(p), winsound.SND_FILENAME | winsound.SND_ASYNC)
                show("talking", text=sentence, loud=loud)
                while time.time() < end and wanted() and not listening():
                    if patient:
                        REPLY.touch()
                    time.sleep(.05)
                if time.time() >= end or not wanted():
                    break
                winsound.PlaySound(None, 0)     # they started talking: stop, wait, and say this sentence again
                show(then)
                if not hold():
                    break
            if not patient and listening():
                break
        winsound.PlaySound(None, 0)
        if patient:
            REPLY.unlink(missing_ok=True)
        done = done and wanted()
        if wanted():
            show(then)
            if not done:
                NOW.write_text("stop")
        th.join(timeout=5)
        return done


def main():
    what = sys.argv[1] if len(sys.argv) > 1 else ""
    if what == "hook":
        # only for a person at the terminal, never for the nightly check-in
        if os.environ.get("CLAUDE_CODE_ENTRYPOINT", "cli") != "cli":
            return
        said = json.loads(sys.stdin.buffer.read().decode("utf-8")).get("last_assistant_message") or ""
        OVER.write_text("over")
        if OFF.exists():
            return show("idle")
        # a small job that already answered with its "done" sound needs no words, unless there is more to say
        try:
            quiet = time.time() - (HERE / "done.txt").stat().st_mtime < 45 and len(said.split()) <= 16 and "?" not in said
        except OSError:
            quiet = False
        (HERE / "done.txt").unlink(missing_ok=True)
        if quiet:
            return show("idle")
        if speak(short(said)) and asks(said):
            ASK.write_text("ask")              # the widget now listens for a moment
    elif what == "update":
        update()
    elif what == "say":
        speak(sys.argv[2])
    elif what == "render":
        os.makedirs(sys.argv[3], exist_ok=True)
        make(clean(sys.argv[2]), sys.argv[3], lambda p: None, lambda: True)


if __name__ == "__main__":
    main()
