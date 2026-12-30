# Slidventure

An endless 3D downhill game for Android and iPhone, made in Unity. "Slidventure" is a working name.

**Status:** Stage 1, the core ride. See [CHECKLIST.md](CHECKLIST.md) and the [game plan](Slidventure-Game-Plan.pdf).

<p>
<img src="Docs/Screenshots/title.png" width="180"> <img src="Docs/Screenshots/ride.png" width="180"> <img src="Docs/Screenshots/trick.png" width="180"> <img src="Docs/Screenshots/snowball.png" width="180"> <img src="Docs/Screenshots/game-over.png" width="180">
</p>

## Play

Open the folder in Unity **6000.3.29f1**, open `Assets/_Project/Scenes/Game.unity` and press Play. Set the Game view to a portrait phone size.

| Action | Phone | Keyboard |
|---|---|---|
| Steer | Drag left or right | Left and right arrows, or A and D |
| Jump | Swipe up | Up arrow, W or Space |
| Duck, or drop quickly in the air | Swipe down | Down arrow or S |
| Trick | Tap while in the air | E |

Small bumps and side scrapes bring the snowball closer. Hitting something big, falling into a gap or being caught ends the run. Orange orbs and clean riding push the snowball back.

## Build

In Unity, use the **Slidventure** menu: *Build Android APK (test)* or *Build Windows (test)*. Files go to `Builds/`.

## Where things are

| Folder in `Assets/_Project` | What it holds |
|---|---|
| `Scripts/Core` | The rules of the ride, without any graphics. `Tuning.cs` has every number that changes how it feels. |
| `Scripts/Game` | Everything you see: slope, models, rider, snowball, camera, effects, screens and controls |
| `Editor` | Project setup and builds |
| `Tests` | Automatic tests. Run them in *Window > General > Test Runner*. |

All models are made in code. The font is Lilita One, under the SIL Open Font License in `Assets/_Project/Licenses`.

## Self-playing test

Test builds can play themselves and save screenshots: `Slidventure.exe -demo ride C:\some\folder` (or `fail`, `long`, `touch`).
