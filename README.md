# Claude widget

Talk to [Claude Code](https://code.claude.com/docs) out loud on Windows. A small glowing shape floats on your desktop, listens for **"Hey, Claude"**, sends what you say when you stop talking, and reads the answer back to you.

![The widget resting on the desktop](docs/widget.png)

*This is an unofficial hobby project. It is not made or endorsed by Anthropic.*

## What it does

- **"Hey, Claude"** starts listening. So does clicking the widget.
- **It sends by itself** about a second after you stop talking.
- **It answers out loud.** Long answers are shortened when spoken, and the full text stays in the terminal.
- **It listens again after asking you a question,** so you can just answer.
- **It turns down music and other apps** while you talk.
- **It shows what is going on:** blue is listening, swirling is working, and gray is not connected. Each reply of the day adds a star.

## What you need

- Windows 10 or 11, 64-bit
- A microphone and speakers
- A Claude account that includes Claude Code. Voice needs you to sign in with a claude.ai account, not an API key.
- About 1 GB of free space

You do not need a graphics card or any programming knowledge.

## Set it up

1. **Install Claude Code.** Open PowerShell from the Start menu, paste this, and press Enter:

   ```powershell
   irm https://claude.ai/install.ps1 | iex
   ```

   Then type `claude`, press Enter, and sign in. If you already installed it with winget, please use the line above anyway, because the widget looks for it there.

2. **Download the widget.** Get `ClaudeWidget-Setup.zip` from the [Releases page](../../releases/latest). The green Code button gives you only the source code.

3. **Unblock and unzip it.** Right-click the zip, choose **Properties**, tick **Unblock** if it is there, and press OK. Then right-click it again and choose **Extract All**.

4. **Double-click `Setup`.** It offers to install Python 3.12 if you don't have it, downloads the voice (about 220 MB, plus a few hundred MB of parts), and asks two questions:
   - whether to wait for "Hey, Claude" with the microphone on
   - whether to start with Windows

5. **Double-click the new Claude icon** on your desktop. The first time, Claude Code asks whether you trust the folder.

Windows may warn that it doesn't recognize the program, because it isn't signed by a registered publisher. The source code is in [`source`](source) if you would rather check it and build it yourself.

## Using it

| To do this | Do this |
|---|---|
| Talk | Say "Hey, Claude", or click the widget |
| Stop without sending | Right-click, then **Stop listening, don't send** |
| Move it or resize it | Drag it, or use the mouse wheel over it |
| Turn "Hey, Claude" off or on | Right-click, then **Listen for "Hey, Claude"** |
| Bring Claude back when it is gray | Right-click, then **Open Claude** |
| Quiet the voice | Type `quiet`, `voice off` or `voice on` in the terminal |

You can minimize the terminal, but don't close it: that is where Claude runs.

## Privacy and safety

- **Waiting for "Hey, Claude" happens only on your computer.** Nothing is recorded or sent. The blue dot shows that the microphone is on.
- **After that, what you say goes to Anthropic** to be turned into text, as with Claude Code's own voice mode. It includes anyone else talking in the room, so let the people around you know.
- **Anyone near the microphone can talk to Claude Code,** which can change files and run programs on your computer. Keep its permission questions on, and turn "Hey, Claude" off when you have company or play a video.
- **The widget types into Claude Code's own window only.** It presses Space, Enter, Esc and Backspace there to start, send and cancel.

## What Setup changes

- Makes a `Claude` folder in your user folder, with everything in it
- Adds a `Claude` icon to your desktop, replacing a shortcut of the same name, and a Startup shortcut if you say yes
- Turns on tap-to-talk voice in `.claude\settings.json`, and keeps a copy of the old file next to it

## If something goes wrong

- **It stays gray:** Claude Code isn't open, or it hasn't had a first message yet. Type `hi` in the terminal.
- **It hears its name but doesn't listen:** there may be unsent words in the terminal. Clear them and try again.
- **It cuts you off, or never sends:** look at `Claude\claude-voice\widget\ears.log`, or ask Claude to. It notes when the microphone opened and closed, not what you said.
- **No sound:** check the default speakers in Windows, and type `voice on` in the terminal.

## Remove it

Right-click the widget and choose **Close**. Then delete the `Claude` icon on the desktop, the `Claude` folder in your user folder, and `Claude widget` in the Startup folder (press Windows + R and type `shell:startup`). The `Claude` folder also holds anything you made with Claude in there, so look before you delete it.

## Good to know

It was built for one person's computer and has been tested on only that one. If it doesn't work on yours, please open an issue and include the end of `ears.log`.

To build the program yourself, install the .NET 9 SDK and run `source\build.cmd`. Credits for the voice and other parts are in [THIRD-PARTY.md](THIRD-PARTY.md).

## License

[MIT](LICENSE): use it, change it and share it, as long as the credit stays. The parts Setup downloads have their own licenses, listed in [THIRD-PARTY.md](THIRD-PARTY.md).
