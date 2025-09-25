# OneShot: Project Chorus  

The mod logs all the dialogues of the game (since there are fan translations or mods with their own text) and supports matching text fragments with external audio files.

## Features
- Logging incoming texts from different sources and at different levels.
- JSON bank with hierarchy: level → patch → text → audio file name.
- Support for global keys (__GLOBAL__) for duplicate messages (for example, "[These things don't match.]").
- Auto-playback of audio via NAudio; 
- Harmony patches for integration without editing the game.

## Requirements
- [WorldMachineLoader](https://github.com/ref-err/WorldMachineLoader)

## Installation
1. Download the latest release (if there is one at all, the mod is still in development)
2. Transfer the contents of the archive to the game folder
3. Launch the game via `WorldMachineLoader.exe `

## How to add voice acting
1. Find the key addition entry in the log.:
   - [Bank] Added key under {Level}/{Patch}: '…'
2. Put the file with the desired name in `data/VoiceLines/` and write it in JSON. (This is a temporary solution. In the future, folders with the name of the level will be automatically created, and inside them there will be folders with the name of patches. It's even possible to add folders with
the character's name)

## Audio search behavior (TryPlayAudioForText)
When trying to play, the mod searches for the file in order.:
1. Current level + specified patchName
2. Current level + any patch where there is a key
3. Any level + specified patchName
4. Global search for all levels/patches
5. Fallback — `data/VoiceLines/{filename}`

## Rules of globality
- Patches named `UnknownPatch` and `HintBox.Constructor` are always saved in `__GLOBAL__`.
- Also forced global keys: cleared text equal to `"[These things don't go together.]"`. (In the future, this list can be edited manually. So far, for the test, these lines are specified only in the code)

## Debugging / Logs
- Logs are written through the context of the modifier (in the game). Look for messages like:
- `[Voice] Total fragments: N`
- `[Bank] Added key under ...`
  - `[TryPlayAudio] resolved '...' -> '...'`
  - `No audio filename mapped for this text (lookup='...').`
- If the fragment looks "empty" in the log, check the visible escape characters - the log outputs `\n` as a real hyphen. The mod logs the original with `\n` replaced by `\\n`.

## Common problems and solutions
- "No audio filename mapped" — open the textbank.json, find the key and specify the file.
- File not found — check the folder structure and names (case sensitivity).
- Patching TileMapManager will output the name of the level when changing the map — if the name is not defined, CurrentLevelName = `map{ID}`.
