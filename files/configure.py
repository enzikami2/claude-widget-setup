"""Connects Claude Code to the voice, on this computer.   configure.py HOME-FOLDER-OF-CLAUDE-SETTINGS"""
import json, shutil, sys, time
from pathlib import Path
HERE = Path(__file__).resolve().parent; WORK = HERE.parent; USER = Path(sys.argv[1])
def load(p):
    try: return json.loads(p.read_text(encoding="utf-8-sig")) if p.exists() else {}
    except ValueError: sys.exit(f"{p} could not be read, so nothing was changed in it. Ask Claude to look at that file.")
def save(p, d):
    p.parent.mkdir(parents=True, exist_ok=True)
    if p.exists(): shutil.copy2(p, p.with_name(p.name + time.strftime(".before-widget-%Y%m%d-%H%M%S")))
    p.write_text(json.dumps(d, indent=2, ensure_ascii=False), encoding="utf-8")
py = str(HERE / ".venv" / "Scripts" / "python.exe").replace("\\", "/")
def run(script, *args, **more): return {"hooks": [{"type": "command", "command": py, "args": [str(HERE / script).replace("\\", "/"), *args], **more}]}
want = {"Stop": run("speak.py", "hook", **{"async": True, "timeout": 900}), "UserPromptSubmit": run("listen.py", timeout=10),
        "PostToolUse": run("step.py", **{"async": True, "timeout": 10}), "PreToolUse": run("speak.py", "update", **{"async": True, "timeout": 120})}
p = WORK / ".claude" / "settings.local.json"; d = load(p); u = USER / "settings.json"; e = load(u)
for k, v in want.items():               # keep anything else that is there; replace only our own
    d.setdefault("hooks", {})[k] = [x for x in d.get("hooks", {}).get(k, []) if "claude-voice" not in json.dumps(x)] + [v]
save(p, d)
e["voice"] = {**(e.get("voice") or {}), "enabled": True, "mode": "tap"}; e["voiceEnabled"] = True; save(u, e)
c = WORK / "CLAUDE.md"
if not c.exists(): shutil.copy2(HERE / "CLAUDE.md", c)
print("  Connected.")
