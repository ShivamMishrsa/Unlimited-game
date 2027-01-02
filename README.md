# Slidventure

An endless 3D downhill game for Android and iPhone, made in Unity. "Slidventure" is a working name.

**Status:** version 0.19.0. The game is complete in test mode: 9 worlds, 3 rides, 8 riders, ads and shop (test ads and a pretend shop, no real money). Store pictures, videos and texts are ready. Open: phone tests, accounts, the online leaderboard, cloud save and the iPhone build. See what the [owner has to do](Docs/Owner-list.md), the [checklist](CHECKLIST.md) and the [game plan](Slidventure-Game-Plan.pdf).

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

Eight riders, each with one small power that always works, and one big power. Thirty coins fill the big one up, and a double-tap uses it. Both are off in the daily challenge.

| Rider | Power | Big power | How to get |
|---|---|---|---|
| Kai | Starts with a shield | **Hero shield:** smashes through everything | Free |
| Luna | Tricks give 20% more points | **Super trick:** flies up and spins for 500 points | 200 tricks and 16,000 coins |
| Pip | Steers better on ice and water | **Ice dash:** a fast slide through everything, even over gaps | 50,000 m on the tube and 75,000 coins |
| Max | Power-ups last 20% longer | **Power party:** magnet, shield and double score together | 500 power-ups and 130,000 coins |
| Zuri | Finds more gems and shortcuts | **Gold rush:** every coin counts three times | 1,000 gems and 220,000 coins |
| Bolt | Always pulls in close coins | **Lightning:** pulls in all coins from far ahead | 50,000 points in one run and 350,000 coins |
| Yuki | Danger starts further behind | **Deep freeze:** the danger and everything that moves stand still | Ride 75,000 m in the snow |
| Coco | Falls slowly after jumps | **Leaf glider:** floats over everything | Do 3,000 tricks |

Sixteen special rides have their own shape and a very small bonus while they are ridden:

| Ride | Bonus | Coins |
|---|---|---|
| Race Sled | 5% more points | 15,000 |
| Snow Scooter | Tricks give 15% more points | 40,000 |
| Dragon Sled | 5% more coins | 70,000 |
| Rocket Sled | 10% more coins | 120,000 |
| Banana Sled | Tricks give 25% more points | 160,000 |
| Royal Sleigh | 10% more coins and points | 250,000 |
| Duck | 5% more points | 12,000 |
| Donut | 5% more coins | 35,000 |
| Shark | 10% more coins | 80,000 |
| Turtle | 10% more points | 120,000 |
| Unicorn | 10% more coins and points | 200,000 |
| Eagle Wings | 5% more points | 25,000 |
| Paper Plane | 5% more coins | 55,000 |
| Dragon Wings | 10% more coins and points | 130,000 |
| Butterfly | 25% more for tricks, 5% more points | 180,000 |
| Phoenix | 10% more of everything | 300,000 |

<img src="Docs/Screenshots/ride-dragon.png" width="180"> <img src="Docs/Screenshots/ride-shark.png" width="180"> <img src="Docs/Screenshots/ride-wings.png" width="180">

- **Shop:** riders, sixteen special rides, three colours for each ride (5,000 to 25,000 coins), and five upgrades for each power-up (1,500 to 35,000 coins).
- **Missions:** three at a time. Finishing all three raises all points by 0.1, up to x3.
- **World stamps:** ride 300 m in a world for its stamp. All nine give the Rainbow rides.
- **Daily gift:** seven gifts in a row. A missed day does not reset it.
- **Daily challenge:** the same slope for everyone, without rider powers or upgrades.
- **Saving:** one file with a backup, written after every run and purchase, and when the game goes to the background.

The first time a ride needs a gesture, the game slows down and shows a picture of it.

Small bumps and side scrapes bring the danger closer. Hitting something big, falling into a gap or being caught ends the run. Orange orbs and clean riding push the danger back.

### Sudden obstacles and sharp bends

After 260 m some obstacles are not seen until the last moment: barrels roll in from the side, rocks fall, bars drop, and in the air walls and pillars rise. There are 1.5 seconds to react at first and 1 second later (a little more on the tube and the kite). An alarm sounds, and red rings show where things will land. Before each one the slope is empty, and there is always a way past.

Every 300 m or so there is a sharp bend with arrow boards. It pushes the rider to the outside, and often something sudden waits behind it.

### Storms

About once in every world the weather turns, never in the first 300 m. The name of the storm shows two seconds before it hits.

| World | Chased by | Storm |
|---|---|---|
| Snow Mountain | Avalanche | Blizzard, side wind |
| Desert Dunes | Wall of sand | Sandstorm, side wind |
| Volcano | Lava with a dark crust | Eruption: burning rocks fall on glowing marks |
| Rainy Town | Muddy flood with barrels and planks | Heavy rain, lightning, wet streets, side wind |
| Jungle River | Elephant herd in dust | Tropical rain, the river runs faster |
| Ice Cave | Breaking roof | Ice quake: icicles fall on marked spots, the ice cracks |
| Canyon Cliffs | Storm cloud | Strong gusts and dust twisters |
| Sky Islands | Thunder cloud | Lightning strikes marked spots |
| Neon City | Drone with a searchlight | Night storm, wet roofs, flickering neon |

Every storm moves the rider: gusts push to one side, and in the volcano and the ice cave the shaking ground pushes left and right in turn. Gusts push up to 45 % harder at top speed, can always be steered against, and drop near tunnels and roofs.

The two rivers (Rainy Town and Jungle River) have real waves that lift the tube and everything that floats, and get higher in a storm. Strikes always show a mark first.

<img src="Docs/Screenshots/storm-dunes.png" width="180"> <img src="Docs/Screenshots/storm-town.png" width="180"> <img src="Docs/Screenshots/storm-snow.png" width="180"> <img src="Docs/Screenshots/storm-volcano.png" width="180">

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

Gems are worth 3 coins each. Lines of coins get rarer the longer the ride, so a long run is for the score and not for getting rich.

## Money and privacy

<p>
<img src="Docs/Screenshots/second-chance.png" width="180"> <img src="Docs/Screenshots/coins.png" width="180"> <img src="Docs/Screenshots/age.png" width="180">
</p>

Everything here runs in **test mode**: Google's public test ads, and Unity's pretend store, which takes no money.

| Ad | When | Player gets |
|---|---|---|
| Chosen by the player | After a crash, once per run, from 100 m; not in the daily challenge | Rides on with the same score |
| Chosen by the player | After a run with 15 coins or more | The coins of that run again |
| Chosen by the player | Title screen, or after a run with fewer coins | A power-up at the start of the next ride |
| Chosen by the player | Daily page, once a day after the normal gift | 150 coins |
| Between runs | After the crash, before the score. Not in the first 5 runs, at least 3 runs and 150 seconds apart, never soon after another ad or after opening the game | |

- **Age:** the first start asks for the year of birth. If the birthday of this year may still be to come, the lower age counts.
- **Under 13:** only ads the player chooses, marked for children, with the mildest content. No real-money shop.
- **Europe and the UK:** Google's consent screen comes before any ad. It needs an AdMob account to show the real form.
- **Purchases:** starter pack, Remove Ads and three coin packs. Remove Ads stops the ads between runs; the ones a player chooses stay. The stores set the prices.
- **Numbers:** days, runs, ads and estimated earnings are counted on the phone only. In *Settings*, tap the version five times to see them. Nothing is sent yet.
- **Privacy policy:** [draft](Docs/privacy-policy.md).

The rules are in `Scripts/Core/Money.cs`; `Ads.cs`, `Shop.cs` and `GameMoney.cs` connect them to the game. Live ad units and signing keys never go into this repo.

## Build

In Unity, use the **Slidventure** menu: *Build Android APK* or *Build Windows*. Files go to `Builds/`.

*Build for Google Play* makes a signed `.aab` with the real shop. It reads the key, password and ad IDs from `C:/dev/slidventure-private/release.json`, outside this repo (`Tools/make_signing_key.ps1` makes it). Ads stay test ads until `liveAds` is `true` there. *Export iPhone project* is not tried yet.

## Store pictures and videos

<p>
<img src="Docs/Store/feature.png" width="560">
</p>

The finished pictures and videos are in [Docs/Store/media](Docs/Store/media). The parts `posters`, `film-snow`, `storm-snow` (or another world) and `power-kai` (or another rider) of the self-playing test record the material. `python Tools/make_store.py <recordings> <output>` then makes the icon, screenshots and six videos of 10 to 13 seconds (needs `pillow`, `numpy` and `imageio-ffmpeg`). The texts are in [Docs/Store](Docs/Store).

## Where things are

| Folder in `Assets/_Project` | What it holds |
|---|---|
| `Scripts/Core` | The rules of the ride, without any graphics. `Tuning.cs` has every number that changes how it feels. |
| `Scripts/Game` | Everything you see: worlds (`Worlds.cs` has the colours and texts of each), models, rides, dangers, camera, effects, hints, screens and controls |
| `Editor` | Project setup and builds |
| `Tests` | Automatic tests. Run them in *Window > General > Test Runner*. |

Materials such as bark, rock, brick, snow, water and leaves are drawn by the shaders in `Assets/_Project/Shaders`; `Surfaces.cs` says which colour gets which material.

All models, music and sounds are made in code (`Tools/make_audio.py` makes the sounds and `Tools/make_music.py` the songs). See [LICENSES.md](LICENSES.md).

If a phone cannot keep up, `Quality.cs` lowers the drawing sharpness and shadow distance by itself.

## Self-playing test

`-demo look-town` takes four quick pictures of a world; `SLIDE_LEVEL=0` to `4` picks the quality level (0 has real reflections, 4 is for the slowest phones). The Windows build can play itself and save screenshots, without sound; add `-batchmode` to run it without a window: `Slidventure.exe -demo snow C:\some\folder` (or `dunes`, `volcano`, `town`, `jungle`, `icecave`, `canyon`, `sky`, `city`; `danger-`, `special-`, `weather-` or `storm-` before a world; `fail`, `long`, `touch`, `powers`, `extras`, `riders`, `skins`, `rides`, `menus`, `money`, `store`, `child`, `save1` to `save3`, `hints-snow`, `hints-jungle`, `hints-canyon`, `posters`, `film-` before a world).
