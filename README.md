# Bushido

An action game with a Japanese paper-theater (*kamishibai*) look, built in **Unity 6** and **C#**. A wandering samurai travels a campaign map and defends villages from yōkai: you slash with mouse or touch gestures, block boss attacks by drawing symbols, trace seals, and finish each encounter with a single draw of the katana.

**Status:** playable beta (v0.4) for Windows and Android. Download it from [Releases](../../releases).

## Features

- **Gesture-based combat.** Swipe to cut and trace symbols to block. Every stroke leaves ink and gets instant feedback (hit-stop, sound, particles).
- **Bosses with phases.** Each boss has guard and break windows, counterattacks and a ritual finisher (*The Twin Lanterns*, *The Rain Umbrella*).
- **Campaign map.** Unlockable nodes, repeatable missions, rank-based grading (Perfect/S/A/B/C) and saved progress.
- **Scoring system.** Combos, top-of-arc bonuses, frenzy mode and a "judgement cut" meter.
- **Procedural art.** Paper, scroll and ink effects are generated in code and rendered with a custom URP shader.
- **Runs on desktop and mobile.** The same input pipeline handles mouse and touch.

## Code tour

All game code lives in `Assets/Bushido/Scripts/` (about 12k lines of C#). `BushidoPrototype` is split into `partial` files by responsibility:

| System | Entry files |
|---|---|
| Game flow and screens | `BushidoPrototype.cs`, `BushidoPrototypeUI.cs`, `BushidoScrollPaper.cs` |
| Campaign and progress | `BushidoCampaignBoard.cs`, `CampaignProgress.cs`, `CampaignInkArt.cs` |
| Waves and cutting | `FrogSlicer.cs`, `BushidoCutFeedback.cs`, `BushidoSwingFeedback.cs` |
| Boss and defense | `BushidoBossDuel.cs`, `BushidoDefense.cs`, `BushidoBossRitual.cs`, `BushidoSpiritSeal.cs` |
| Katana and finisher VFX | `BushidoKatana.cs`, `KatanaSpiritVfx.cs` |

Editor validation tools are in `Assets/Bushido/Editor/`. Blender helper scripts (Python) are in `Tools/`.

## Run from source

1. Open the folder in Unity Hub with **Unity 6000.6.7f1**.
2. Open `Assets/Scenes/CampaignMap.unity` and press Play.
3. Pick an unlocked node on the map and travel to it.

**Controls:** drag with the mouse or a finger to cut. Press `J` for the judgement cut and `Esc` to pause.

## Credits

Programming, game design and procedural art: **Hans Fraustro Flor**.

Third-party assets are all CC0, MIT or OFL. Each one has its source and license file in `Assets/Bushido/Resources/ThirdParty/`:
- Quaternius (CC0)
- Poly Haven (CC0)
- Grab3D (CC0)
- OpenGameArt (CC0)
- Pavel Kutejnikov's Chain (CC0)
- Stylized Trees by Mert Ozan Katipoglu (MIT)
- The Cinzel font (OFL)
