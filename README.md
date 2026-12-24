# Assiut Corniche Rush

Two-player split-screen Unity racing game (Computer Animation Project 2).
Assiut / Nile Corniche identity, English UI, two tracks, six-car garage,
checkpoints + respawn, power-ups (nitro / shield / oil / jump pad), SFX/VFX.

## Unity version

- **Unity 6000.6.4f1** (Unity 6.6) - use this exact version.
- Open with Unity Hub: Add project from disk, select this folder, open.
- First open regenerates `Library/` - this takes a while, that is normal.
- Scenes: `Assets/Scenes/MainMenu.unity`, `Track1_Corniche.unity`,
  `Track2_NightCorniche.unity` (already in Build Settings in this order).

## Controls

- Player 1: W/A/S/D drive, Left Shift nitro, Space handbrake
- Player 2: Arrow keys drive, Right Shift nitro, Right Control handbrake
- Garage: A/D or arrows browse, Enter confirm (Player 1 then Player 2), Esc back
- Esc pause, any key/click skips the intro cinematic

## Team workflow (read before editing)

1. **Pull before you start, pull again before you push.**
2. **One branch per person / feature**, e.g. `feature/new-cars`,
   `feature/track3`, `fix/hud`. Never commit straight to `main`.
3. **Never edit the same scene at the same time as a teammate.**
   Unity scenes do not merge well. Claim a scene in the team chat first
   ("I am in Track1 today"), or build your part as a prefab in your own
   scene and place it into the shared scene in one short session.
4. New cars: add the imported model + prefab, wire it into the garage
   list, keep stats in the same range as existing cars.
5. New tracks: duplicate an existing track scene, rename it, add it to
   Build Settings and the track-select screen.
6. Commit small and often with clear messages. Push your branch and open
   a pull request to `main`; one teammate reviews before merge.
7. Do not commit `Library/`, `Temp/`, `Logs/`, builds or `.exe` files -
   `.gitignore` already covers them. Large binary assets go through
   Git LFS (`.gitattributes`); install Git LFS once: `git lfs install`.
8. Hard project rules: imported 3D car models only (no primitive cars),
   manually assembled scenes (no world-builder/generator scripts),
   all menus/HUD/instructions in English.
