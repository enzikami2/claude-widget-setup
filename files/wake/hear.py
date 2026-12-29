"""Listens for "Hey, Claude" with Whisper, on this PC only. Nothing is saved, and nothing is sent anywhere.

It keeps the last few seconds of sound in memory. When somebody starts to speak after a pause, it reads the
first moments, checks them for the name, and forgets them. The widget starts it and reads its lines:
  ready          the microphone is open
  wake 0.93      it heard its name, and how sure it is
  voice 0.87     ten times a second while the widget asks ("talk on"): how likely it is that somebody is talking
  heard ...      only with --practice: what it made of each sound"""
import os, sys, re, time, threading, queue, collections, math
os.environ["HF_HUB_OFFLINE"] = "1"          # never go online
import numpy as np
from pathlib import Path

HERE, RATE, STEP = Path(__file__).resolve().parent, 16000, 512          # 32 ms at a time
NAME = re.compile(r"^\W*(?:hey|hay|hi|hei|ok|okay|a|eh|he)\W+(?:claude|claud|clawd|clawed|cloud|clod|clode|klaud|klaude|klode|clyde)\b(?!\s+(?:storage|computing|server|cover))", re.I)

def load():
    from faster_whisper import WhisperModel
    return WhisperModel(str(HERE / "whisper-base.en"), device="cpu", compute_type="int8", cpu_threads=4)

def read(model, sound):
    parts, _ = model.transcribe(sound, language="en", beam_size=3, temperature=0, without_timestamps=True, condition_on_previous_text=False, hotwords="Hey Claude")
    parts = list(parts)
    if not parts: return "", 0.0
    return " ".join(p.text for p in parts).strip(), math.exp(sum(p.avg_logprob for p in parts) / len(parts)) * (1 - max(p.no_speech_prob for p in parts))

ANYWHERE = re.compile(r"\b(?:hey|hay|okay|ok)\W+(?:claude|claud|clawd|cloud|klaud|klaude)\b(?!\s+(?:storage|computing|server|cover))", re.I)

class Voice:
    """Is somebody talking? Silero's voice detector, which hears past steady noise such as a vacuum cleaner."""
    def __init__(self):
        from faster_whisper.vad import get_vad_model
        self.run, self.h, self.c, self.tail = get_vad_model().session.run, np.zeros((1, 1, 128), "f4"), np.zeros((1, 1, 128), "f4"), np.zeros(64, "f4")
    def __call__(self, x):
        o, self.h, self.c = self.run(None, {"input": np.concatenate([self.tail, x])[None].astype("f4"), "h": self.h, "c": self.c}); self.tail = x[-64:]
        return float(np.ravel(o)[0])

class Ear:
    """Finds the first moments of each time somebody starts to speak. If talking never stops (singing, a television), it looks again every so often."""
    LONG, QUIET, AGAIN = 1.9, .36, 1.4
    def __init__(self): self.voice, self.back, self.cut, self.still, self.on, self.done, self.p, self.since = Voice(), collections.deque(maxlen=int(2.1 * RATE / STEP)), [], 9, False, False, 0., 0.
    def feed(self, x):
        """Gives back (sound, True if it is the start of speech) when there is something to read."""
        self.p = self.voice(x); dt = len(x) / RATE; loud = self.p > (.35 if self.on else .5); self.still = 0 if loud else self.still + dt; out = None
        if self.on:
            self.since += dt
            if not self.done:
                self.cut.append(x); n = len(self.cut) * dt
                if n > self.LONG or self.still > self.QUIET:
                    self.done, self.since = True, 0.
                    if n - self.still > .28: out = np.concatenate(self.cut), True
                    self.cut = []
            elif self.since > self.AGAIN: self.since = 0.; out = np.concatenate(list(self.back) + [x]), False
            if self.still > self.QUIET: self.on = False
        elif loud: self.on, self.done, self.cut = True, False, list(self.back)[-12:] + [x]
        self.back.append(x); return out

def main():
    import sounddevice as sd
    practice, box = "--practice" in sys.argv, queue.Queue(maxsize=200)
    ask = [False]
    def orders():
        for l in sys.stdin: ask[0] = l.strip() == "talk on"
        os._exit(0)                                     # the widget has gone
    threading.Thread(target=orders, daemon=True).start()
    model, ear = load(), Ear(); read(model, np.zeros(RATE, np.float32))
    def got(x, n, t, s):
        try: box.put_nowait(x[:, 0].copy())
        except queue.Full: pass
    with sd.InputStream(samplerate=RATE, channels=1, dtype="float32", blocksize=STEP, callback=got):
        print("ready", flush=True)
        best, count = 0., 0
        while True:
            try: x = box.get(timeout=5)
            except queue.Empty: print("microphone went quiet", flush=True); os._exit(1)          # unplugged: the widget starts it again
            cut = ear.feed(x)
            best, count = max(best, ear.p), count + 1
            if count == 3:
                if ask[0]: print(f"voice {best:.2f}", flush=True)
                best, count = 0., 0
            if cut is None or ask[0]: continue          # while Claude Code is listening, there is no name to wait for
            cut, start = cut; t = time.time(); text, sure = read(model, cut * min(20, .5 / (np.abs(cut).max() + 1e-6)))
            if practice: print(f"heard {sure:.2f} {time.time() - t:.2f}s loud {np.abs(cut).max():.2f} | {text}", flush=True)
            if (NAME if start else ANYWHERE).search(text): print(f"wake {sure:.2f}", flush=True)

if __name__ == "__main__": main()
