"""Downloads the voice and the "Hey, Claude" listener from their official pages, and checks each file is exactly the expected one."""
import hashlib, sys, time, urllib.request
from pathlib import Path
HERE = Path(__file__).resolve().parent; HF = "https://huggingface.co/"
EAR = HF + "Systran/faster-whisper-base.en/resolve/3d3d5dee26484f91867d81cb899cfcf72b96be6c/"
VOICE = HF + "rhasspy/piper-voices/resolve/b35e8d70c72a6e090b48d2886a80bce91d8a9593/en/en_GB/vctk/medium/"
FILES = [
    (VOICE, "voices/en_GB-vctk-medium.onnx", "fc3d92d266b1a6c03af2a38215e0eee430ca7fb360f641d7c3dcb17c7670c0f3"),
    (VOICE, "voices/en_GB-vctk-medium.onnx.json", "8cc5a7678bf893c35cb6fde5d0812fb7e2b63e1eef54db250afd525277471f2d"),
    (EAR, "wake/whisper-base.en/model.bin", "2a166925539a16005f14ff328359f9b9adb9dc4fb631bb3b227526862e93e2ef"),
    (EAR, "wake/whisper-base.en/config.json", "f3bc3821e9fc76a27bae538e11ae5b677dcdd352b4600429ce7951d398569aeb"),
    (EAR, "wake/whisper-base.en/tokenizer.json", "929c5252409436dce1b38a75d1abbcb5e132d170d8e324e4e04ed915fa2d22df"),
    (EAR, "wake/whisper-base.en/vocabulary.txt", "ff77588746d3a2595d32ab5b69ffd7b95ce2441ac57533cb66fc3eb575a115cf"),
]
def digest(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        while b := f.read(1 << 20): h.update(b)
    return h.hexdigest()
def get(url, to):
    part = to.with_name(to.name + ".part"); to.parent.mkdir(parents=True, exist_ok=True)
    with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "claude-widget-setup"}), timeout=60) as r, open(part, "wb") as f:
        size, done, last = int(r.headers.get("Content-Length") or 0), 0, 0
        while b := r.read(1 << 20):
            f.write(b); done += len(b)
            if size > 5e6 and time.time() - last > .5: last = time.time(); print(f"\r    {to.name}: {done * 100 // size}%  ", end="", flush=True)
        if size > 5e6: print(f"\r    {to.name}: 100%  ")
    return part
for base, name, want in FILES:
    to = HERE / name
    if to.exists() and digest(to) == want: continue
    for turn in range(3):
        try:
            part = get(base + to.name, to)
            if digest(part) != want: part.unlink(); raise OSError("the file was not the expected one")
            part.replace(to); break
        except OSError as e:
            if turn == 2: sys.exit(f"  {to.name} could not be downloaded: {e}")
            time.sleep(2)
