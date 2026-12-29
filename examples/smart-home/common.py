"""Shared by the examples: where private keys are kept, and the widget's "done" sound."""
from pathlib import Path
HERE = Path(__file__).resolve().parent
KEYS = HERE / "key"; KEYS.mkdir(exist_ok=True)          # private: never share, upload or commit this folder
VOICE = HERE.parent / "claude-voice"

def done():
    """Play a short sound. The widget then stays silent if Claude's written reply is 16 words or fewer, with no question."""
    if (VOICE / "done.wav").exists():
        import winsound
        (VOICE / "done.txt").write_text("done")
        winsound.PlaySound(str(VOICE / "done.wav"), winsound.SND_FILENAME)
