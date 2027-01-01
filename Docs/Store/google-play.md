# Google Play: texts and answers

Copy these into the Play Console. "Slidventure" is a working name: replace it everywhere when the final name is chosen.
Checked against Google's pages in December 2026. The forms change, so read each question again before answering.

## Store page

**App name** (up to 30 characters)

> Slidventure: Downhill Escape

**Short description** (up to 80 characters)

> Slide, float and fly down 9 wild worlds. How far can you go before it gets you?

**Full description** (up to 4,000 characters)

> The slope never ends, and something is right behind you.
>
> Race downhill on a sled, float through rivers in a tube and glide between cliffs under a kite. Every run starts in a random world and flows into the next one without stopping. Dodge, jump, duck, do tricks in the air and beat your best score.
>
> 9 WORLDS, 9 DANGERS
> • Snow Mountain: outrun a growing avalanche
> • Desert Dunes: jump the dunes ahead of a sandstorm
> • Volcano: rocks fall and lava follows
> • Rainy Town: ride the flood over the rooftops
> • Jungle River: waterfalls, vines and stampeding elephants
> • Ice Cave: slide up the walls while the roof comes down
> • Canyon Cliffs: glide through the storm
> • Sky Islands: wind tunnels and bouncy clouds
> • Neon City: fly from roof to roof with a giant drone behind you
>
> WILD WEATHER
> Sandstorms, blizzards, floods, eruptions and lightning. Every world has its own storm, and you can see the wind.
>
> ANIMALS EVERYWHERE
> Penguins on their bellies, camels, flamingos, mountain goats and even flying whales. Every world has its own animals and its own song.
>
> 8 POWER-UPS
> Magnet, shield, rocket, double score, giant, ghost, slow motion and freeze. Upgrade the ones you like.
>
> 8 RIDERS
> Each has a small power of their own, and a big one: collect coins, then double-tap to smash through everything, freeze the danger or float over it all. Meet Pip the penguin, Bolt the robot, Yuki the yeti and Coco the red panda.
>
> ALWAYS SOMETHING TO DO
> • Missions that raise your score for good
> • A daily gift. Miss a day and you lose nothing
> • A daily challenge with the same slope for everyone
> • World stamps and new colours for your rides
> • Sixteen special rides: a dragon sled, a unicorn tube, a phoenix and more
>
> EASY TO START
> Drag to steer, swipe up to jump, swipe down to duck, tap in the air for a trick. The game shows you how, once, and then lets you ride. You can also play without internet.
>
> The game is free. It has ads and optional purchases.

**Pictures and video:** in the [media](media) folder, made by `Tools/make_store.py`.

| Google asks for | File |
|---|---|
| Icon, 512 × 512 | `icon-512.png` |
| Wide picture, 1024 × 500 | `feature-1024x500.png` |
| Phone screenshots, 1080 × 1920, at least 3 for games | `phone-1.png` to `phone-8.png` |
| Video: a YouTube address, ads on the video turned off | upload `video-worlds.mp4` |

**Category:** Game, Arcade. **Contact email:** yours; it will be public.

## App content forms

| Form | Answer |
|---|---|
| Privacy policy | The public address of `Docs/privacy-policy.md` |
| Ads | Yes, the app contains ads |
| App access | All parts are available without special access |
| Target age | 13-15, 16-17, 18 and over |
| Could it appeal to children by accident? | Yes. The art is colourful, so say so honestly. The age question at first start and the child mode exist for this |
| Advertising ID | Yes, for advertising (used by the Google Mobile Ads package) |
| News, health, finance, government | No |

If Google decides that children are part of the audience, its Families rules apply. The game was made with them in mind, but read them again then.

### Data safety

The game itself sends nothing. Google's ad package collects data, and that counts as ours. This follows Google's own page about the package, version 25.6.0.

| Data type | Collected | Shared | Purpose | Needed or optional |
|---|---|---|---|---|
| Approximate location (from the IP address) | Yes | Yes | Ads, analytics, fraud prevention | Needed |
| App interactions | Yes | Yes | Ads, analytics, fraud prevention | Needed |
| Crash logs and diagnostics | Yes | Yes | Ads, analytics, fraud prevention | Needed |
| Device or other IDs | Yes | Yes | Ads, analytics, fraud prevention | Needed |

- **Encrypted while it is sent:** yes.
- **Can people ask to delete data:** the game has no account and keeps nothing on a server. Read the choices of the form carefully here.
- **Year of birth, progress, purchase receipts:** not declared, because they stay on the phone. Google Play's own billing collects payment data under its own terms.
- **If Firebase or a leaderboard is added later, this table must change.**

### Content rating

| Question | Answer |
|---|---|
| Category | Game |
| Violence | No fighting, blood or weapons. Cartoon riders fall over when they hit something |
| Fear | Very mild: an avalanche or a storm chases the rider |
| Sexual content, bad language, drugs, gambling | No |
| Loot boxes or random paid items | No. The free power-up is random, but it is a reward for an ad and never sold |
| Players can talk or share content | No |
| Shares the player's location with other players | No |
| Digital purchases | Yes |

## Products in the Play Console

Create these under *Monetise > Products*. The IDs must be exactly the same.

| Product ID | Type | Suggested price in the US | Suggested price in India |
|---|---|---|---|
| `starter_pack` | One time | $2.99 | ₹149 |
| `remove_ads` | One time | $3.99 | ₹199 |
| `coins_10000` | Can be bought again | $0.99 | ₹49 |
| `coins_40000` | Can be bought again | $2.49 | ₹129 |
| `coins_120000` | Can be bought again | $4.99 | ₹249 |

The prices are a first guess. Google fills in the other countries, and you can change them.

## What is new (first version)

> First version. Nine worlds, eight riders, one very long slope. Tell us how far you got!
