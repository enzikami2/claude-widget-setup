"""Runs after every step Claude finishes: the widget counts them as beads."""
from pathlib import Path
with open(Path(__file__).resolve().parent / "steps.txt", "a") as f: f.write(".")
