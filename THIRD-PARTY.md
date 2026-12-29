# Other people's work this uses

Setup downloads these from their official pages. None of them are stored in this repository.

| What | Used for | License |
|---|---|---|
| [Piper](https://pypi.org/project/piper-tts/) (`piper-tts`) | Speaking | GPL-3.0 |
| [Piper voice `en_GB-vctk-medium`](https://huggingface.co/rhasspy/piper-voices) | The voice, trained on the [VCTK corpus](https://datashare.ed.ac.uk/handle/10283/3443) | Voice repository: MIT. VCTK recordings: CC BY 4.0 |
| [faster-whisper](https://github.com/SYSTRAN/faster-whisper) and [`base.en`](https://huggingface.co/Systran/faster-whisper-base.en) | Hearing "Hey, Claude" | MIT |
| [Silero VAD](https://github.com/snakers4/silero-vad) (inside faster-whisper) | Knowing when you stop talking | MIT |
| [python-sounddevice](https://pypi.org/project/sounddevice/) | The microphone | MIT |

Every other Python package, with its exact version, is in `files/requirements.txt`. The widget program in the release also contains Microsoft's .NET 9 runtime (MIT).

The smart home examples use [androidtvremote2](https://github.com/tronikos/androidtvremote2) (Apache-2.0), [pylutron-caseta](https://github.com/gurumitts/pylutron-caseta) (Apache-2.0) and [TinyTuya](https://github.com/jasonacox/tinytuya) (MIT). You install those only if you use them.
