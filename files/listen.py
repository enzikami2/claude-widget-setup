"""Runs when you send a message: stops the voice, and handles 'quiet', 'voice off' and 'voice on'."""
import json, sys
from pathlib import Path
from state import show
HERE = Path(__file__).resolve().parent
said = json.loads(sys.stdin.buffer.read().decode("utf-8")).get("prompt", "").strip().lower().rstrip(".!")
(HERE / "now.txt").write_text("stop")
(HERE / "over.txt").unlink(missing_ok=True)
(HERE / "ask.txt").unlink(missing_ok=True)
try:        # remember which window Claude Code is in, so clicking the widget can bring it up
    import ctypes
    u = ctypes.windll.user32
    u.GetForegroundWindow.restype = ctypes.c_void_p
    h, name = u.GetForegroundWindow(), ctypes.create_unicode_buffer(80)
    u.GetClassNameW(ctypes.c_void_p(h), name, 80)
    if h and name.value in ("CASCADIA_HOSTING_WINDOW_CLASS", "ConsoleWindowClass"):
        (HERE / "terminal.txt").write_text(str(h))
except Exception:
    pass
try:        # and which running program it is, so the widget can hand it a Space without touching the window
    import os
    from ctypes import wintypes as w
    class PE(ctypes.Structure):
        _fields_ = [("size", w.DWORD), ("use", w.DWORD), ("pid", w.DWORD), ("heap", ctypes.c_size_t), ("mod", w.DWORD),
                    ("threads", w.DWORD), ("parent", w.DWORD), ("pri", w.LONG), ("flags", w.DWORD), ("name", w.WCHAR * 260)]
    k = ctypes.windll.kernel32
    k.CreateToolhelp32Snapshot.restype = ctypes.c_void_p
    snap, e, all_ = ctypes.c_void_p(k.CreateToolhelp32Snapshot(2, 0)), PE(), {}
    e.size = ctypes.sizeof(PE)
    ok = k.Process32FirstW(snap, ctypes.byref(e))
    while ok:
        all_[e.pid] = (e.parent, e.name.lower())
        ok = k.Process32NextW(snap, ctypes.byref(e))
    k.CloseHandle(snap)
    p = os.getpid()
    for _ in range(12):
        p = all_.get(p, (0, ""))[0]
        if all_.get(p, (0, ""))[1] == "claude.exe":
            (HERE / "claude.txt").write_text(str(p))
            break
except Exception:
    pass
reply = None
if said == "quiet":
    reply = "Stopped talking."
elif said == "voice off":
    (HERE / "off.txt").write_text("off")
    reply = "Voice is off. Type: voice on"
elif said == "voice on":
    (HERE / "off.txt").unlink(missing_ok=True)
    reply = "Voice is on."
(HERE / "steps.txt").write_text("")
show("idle" if reply else "thinking")
if reply:
    print(json.dumps({"decision": "block", "reason": reply,
                      "hookSpecificOutput": {"hookEventName": "UserPromptSubmit", "suppressOriginalPrompt": True}}))
