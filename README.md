# Slidventure

An endless 3D downhill game for Android and iPhone, made in Unity. "Slidventure" is a working name.

**Status:** Stage 2, all three rides, is built. It has been played on a phone; the test with friends is still to do. See [CHECKLIST.md](CHECKLIST.md) and the [game plan](Slidventure-Game-Plan.pdf).

<p>
<img src="Docs/Screenshots/title.png" width="180"> <img src="Docs/Screenshots/ride.png" width="180"> <img src="Docs/Screenshots/trick.png" width="180"> <img src="Docs/Screenshots/tube.png" width="180"> <img src="Docs/Screenshots/kite.png" width="180"> <img src="Docs/Screenshots/link.png" width="180"> <img src="Docs/Screenshots/hint.png" width="180"> <img src="Docs/Screenshots/snowball.png" width="180"> <img src="Docs/Screenshots/game-over.png" width="180">
</p>

## Play

Open the folder in Unity **6000.3.29f1**, open `Assets/_Project/Scenes/Game.unity` and press Play. Set the Game view to a portrait phone size.

| Action | Phone | Keyboard |
|---|---|---|
| Steer | Drag left or right | Left and right arrows, or A and D |
| Jump | Swipe up | Up arrow, W or Space |
| Duck, or drop quickly in the air | Swipe down | Down arrow or S |
| Trick | Tap while in the air | E |

A run starts in a random place and changes place about every 40 seconds, with no loading:

| Place | Ride | How it feels | What chases you |
|---|---|---|---|
| Snow | Sled | Quick and sharp | Snowball |
| River | Tube | Slippery, and bounces off side scrapes | Wave |
| Canyon | Kite, with short sled parts | Follows your finger. Drag up to fly over walls and down to pass under arches; it stays at that height. Tap after a rise for a trick | Storm |

The first time a ride needs a gesture, the game slows down and shows a picture of it.

Small bumps and side scrapes bring the danger closer. Hitting something big, falling into a gap or being caught ends the run. Orange orbs and clean riding push the danger back.

## Build

In Unity, use the **Slidventure** menu: *Build Android APK* or *Build Windows*. Files go to `Builds/`.

## Where things are

| Folder in `Assets/_Project` | What it holds |
|---|---|
| `Scripts/Core` | The rules of the ride, without any graphics. `Tuning.cs` has every number that changes how it feels. |
| `Scripts/Game` | Everything you see: places, models, rides, dangers, camera, effects, hints, screens and controls |
| `Editor` | Project setup and builds |
| `Tests` | Automatic tests. Run them in *Window > General > Test Runner*. |

All models are made in code. The font is Lilita One, under the SIL Open Font License in `Assets/_Project/Licenses`.

## Self-playing test

The Windows build can play itself and save screenshots: `Slidventure.exe -demo snow C:\some\folder` (or `river`, `canyon`, `fail`, `danger`, `long`, `touch`, `hints-snow`, `hints-river`, `hints-canyon`).
