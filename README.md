# HideRole — Among Us (MelonLoader)

💬 Join my Discord server for leaks and news about my projects: https://discord.gg/9QCUsCKyFf

Client-only, purely visual mod that hides your role from your own screen so people sitting next to you can't see it.

## What it hides
- Role reveal screen at the start of the game
- Red names (yours and fellow impostors') → white, also in meetings
- Kill / Sabotage / Vent / role-ability buttons (shrunk to zero — hotkeys like Q still work)
- Role description lines in the task list

## Keys
- **H** – shows `Twoja rola: …` in small text next to your cursor for 1 second
- **J** – shows the hidden ability buttons for 1 second
- A small hint with both keys is shown in the bottom-right corner

Keys, reveal time and the hint can be changed in `UserData/MelonPreferences.cfg` under `[HideRole]`.

## Install
1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) (0.7.x) into Among Us and run the game once.
2. Put `HideRole.dll` into the `Mods` folder.

> **Windows Smart App Control** blocks unsigned mod DLLs (and MelonLoader's own files). If the log says
> "Application Control policy has blocked this file", Smart App Control must be off for any MelonLoader mod to load.

## Build
Compile `HideRole.cs` against MelonLoader's `net6` folder and `MelonLoader/Il2CppAssemblies`, targeting .NET 6.
Tested build target: Among Us 2026.12.1, MelonLoader 0.7.3.
