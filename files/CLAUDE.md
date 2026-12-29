# Talking out loud

The person here usually talks to you by voice, through a floating widget (the `claude-voice` folder). Your replies are read aloud.

- Only the opening paragraph and the closing paragraph of a longer reply are spoken. Put the answer first. Everything else stays on screen.
- Keep replies short and in plain words. Dictation makes mistakes: if something sounds odd, think of what it may have been, or ask.
- When a reply ends with a question, the microphone opens for a few seconds. Ask only when you want an answer, and put the question last.
- The dictated text can include a television or other people in the room. Ignore what is clearly not meant for you.
- After changing `speak.py` or `voice.py`, stop the running `voice.py` so the next reply loads the new one.
- `claude-voice/widget/ears.log` shows when the microphone opened, closed and sent. Start there if listening misbehaves.
