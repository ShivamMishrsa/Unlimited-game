# Slidventure

An endless 3D downhill game for Android and iPhone, made in Unity. "Slidventure" is a working name.

**Status:** Stage 5 is built: riders, shop, missions, daily gift and challenge, and saving. The online leaderboard and cloud save are still to do, and it needs a test on a cheap phone and with friends. See [CHECKLIST.md](CHECKLIST.md) and the [game plan](Slidventure-Game-Plan.pdf).

<p>
<img src="Docs/Screenshots/world-dunes.png" width="180"> <img src="Docs/Screenshots/world-volcano.png" width="180"> <img src="Docs/Screenshots/world-town.png" width="180"> <img src="Docs/Screenshots/world-jungle.png" width="180"> <img src="Docs/Screenshots/world-icecave.png" width="180"> <img src="Docs/Screenshots/world-canyon.png" width="180"> <img src="Docs/Screenshots/world-sky.png" width="180"> <img src="Docs/Screenshots/world-city.png" width="180">
</p>

<p>
<img src="Docs/Screenshots/title.png" width="180"> <img src="Docs/Screenshots/ride.png" width="180"> <img src="Docs/Screenshots/trick.png" width="180"> <img src="Docs/Screenshots/rocket.png" width="180"> <img src="Docs/Screenshots/tunnel.png" width="180"> <img src="Docs/Screenshots/lake.png" width="180"> <img src="Docs/Screenshots/pause.png" width="180"> <img src="Docs/Screenshots/tube.png" width="180"> <img src="Docs/Screenshots/kite.png" width="180"> <img src="Docs/Screenshots/link.png" width="180"> <img src="Docs/Screenshots/hint.png" width="180"> <img src="Docs/Screenshots/snowball.png" width="180"> <img src="Docs/Screenshots/game-over.png" width="180">
</p>

## Play

Open the folder in Unity **6000.3.29f1**, open `Assets/_Project/Scenes/Game.unity` and press Play. Set the Game view to a portrait phone size.

| Action | Phone | Keyboard |
|---|---|---|
| Steer | Drag left or right | Left and right arrows, or A and D |
| Jump | Swipe up | Up arrow, W or Space |
| Duck, or drop quickly in the air | Swipe down | Down arrow or S |
| Trick | Tap while in the air | E |

A run starts in a random world and moves to another about every 40 seconds, with no loading. A world never comes back until three others have passed.

| World | Ride | What chases you | What is special |
|---|---|---|---|
| Snow Mountain | Sled | Growing snowball | Slippery frozen lakes, narrow tunnels full of gems |
| Desert Dunes | Sled | Sandstorm | Big jumps off the dunes, sinking sand that slows you |
| Volcano | Sled | Lava | Rocks fall from the sky (a ring shows where), cracks full of lava |
| Rainy Town | Tube | Flood wave | A ramp leads over the rooftops, where the gems are |
| Jungle River | Tube | Stampeding elephants | Waterfalls to jump, swinging vines to duck under |
| Ice Cave | Tube | Collapsing roof | Slide up the walls to reach the gems |
| Canyon Cliffs | Kite and sled | Dark storm | Gliding between the cliffs |
| Sky Islands | Kite and sled | Thunder cloud | Fast wind tunnels, bouncy clouds |
| Neon City | Kite and sled | Giant drone | Gliding from roof to roof |

The sled is quick and sharp. The tube is slippery and bounces off side scrapes. The kite follows your finger: drag up to fly over walls and down to pass under arches, and it stays at that height. Tap after a rise for a trick.

## Progress

<p>
<img src="Docs/Screenshots/shop.png" width="180"> <img src="Docs/Screenshots/missions.png" width="180"> <img src="Docs/Screenshots/daily.png" width="180"> <img src="Docs/Screenshots/coco.png" width="180">
</p>

Eight riders, each with one small power:

| Rider | Power | How to get |
|---|---|---|
| Kai | Starts with a shield | Free |
| Luna | Tricks give 20% more points | 1,000 coins |
| Pip | Steers better on ice and water | 2,000 coins |
| Max | Power-ups last 20% longer | 3,000 coins |
| Zuri | Finds more gems and shortcuts | 4,000 coins |
| Bolt | Always pulls in close coins | 6,000 coins |
| Yuki | Danger starts further behind | Ride 3,000 m in the snow |
| Coco | Falls slowly after jumps | Do 100 tricks |

- **Shop:** riders, four colours for each ride, and five upgrades for each power-up.
- **Missions:** three at a time. Finishing all three raises all points by 0.1, up to x3.
- **World stamps:** ride 300 m in a world for its stamp. All nine give the Rainbow rides.
- **Daily gift:** seven gifts in a row. A missed day does not reset it.
- **Daily challenge:** the same slope for everyone, without rider powers or upgrades.
- **Saving:** one file with a backup, written after every run and purchase, and when the game goes to the background.

The first time a ride needs a gesture, the game slows down and shows a picture of it.

Small bumps and side scrapes bring the danger closer. Hitting something big, falling into a gap or being caught ends the run. Orange orbs and clean riding push the danger back.

### Power-ups

| Power-up | What it does |
|---|---|
| Magnet | Pulls in all coins |
| Shield | Saves you from one crash or fall |
| Rocket | Fast, safe flying |
| Double Score | Twice the points |
| Giant | Smashes obstacles for points, but still falls into gaps |
| Ghost | Passes through obstacles and over gaps |
| Slow Motion | The slope slows down, your steering does not |
| Freeze | Stops the danger |

Gems are worth 5 coins each.

## Build

In Unity, use the **Slidventure** menu: *Build Android APK* or *Build Windows*. Files go to `Builds/`.

## Where things are

| Folder in `Assets/_Project` | What it holds |
|---|---|
| `Scripts/Core` | The rules of the ride, without any graphics. `Tuning.cs` has every number that changes how it feels. |
| `Scripts/Game` | Everything you see: worlds (`Worlds.cs` has the colours and texts of each), models, rides, dangers, camera, effects, hints, screens and controls |
| `Editor` | Project setup and builds |
| `Tests` | Automatic tests. Run them in *Window > General > Test Runner*. |

All models, music and sounds are made in code (`Tools/make_audio.py` makes the audio). See [LICENSES.md](LICENSES.md).

If a phone cannot keep up, `Quality.cs` lowers the drawing sharpness and shadow distance by itself.

## Self-playing test

The Windows build can play itself and save screenshots: `Slidventure.exe -demo snow C:\some\folder` (or `dunes`, `volcano`, `town`, `jungle`, `icecave`, `canyon`, `sky`, `city`; `danger-` or `special-` before a world; `fail`, `long`, `touch`, `powers`, `extras`, `riders`, `skins`, `menus`, `save1` to `save3`, `hints-snow`, `hints-jungle`, `hints-canyon`).
