<p align="center">
  <img src="Marketing/itch_banner_960x240.png" alt="Shards of the Realm" width="760">
</p>

<p align="center">
  A pixel-art action roguelite I'm building solo in Unity, for PC and Android.<br>
  <a href="https://chuckmanorris99.itch.io/shards-of-the-realm"><b>Play it on itch.io</b></a> · version 0.2.0 · in development
</p>

---

You pick a Warrior or a Mage and go down a 24-floor dungeon. Every floor is generated from a seed. Between fights
you pick upgrades, collect scrolls that bend the rules of the next floor, and bring materials back to camp to forge
better gear for the next run.

I'm making it alone: code, game design, balance, UI, store pages. It's also the project where I tie my two
interests together, games and data. The game sends its own telemetry to BigQuery, and I balance it with a
simulator before release and with real player data after it.

<p align="center">
  <img src="Marketing/screens_0.2.0/01_home.png" width="19%" alt="Main menu">
  <img src="Marketing/screens_0.2.0/02_warrior_fight.png" width="19%" alt="Warrior fighting goblins">
  <img src="Marketing/screens_0.2.0/03_warrior_cards.png" width="19%" alt="Choosing an upgrade card">
  <img src="Marketing/screens_0.2.0/04_mage_fight.png" width="19%" alt="Mage casting lightning">
  <img src="Marketing/screens_0.2.0/05_new_enemy_card.png" width="19%" alt="Bestiary card for a new enemy">
</p>

## The game

- **Two classes that play differently.** The Warrior blocks and counters, and his upgrades come as simple cards you
  can read in five seconds. The Mage mixes elements and branches into two subclasses, Runesmith and Elementalist.
- **Eight damage types.** Every enemy has its own weaknesses and resistances, listed in a bestiary card the first
  time you meet it.
- **Bosses with attack patterns** you learn and then punish.
- **A reason to come back:** a camp upgrade tree, a smithy for crafting, curses, mimics, secret rooms.
- **Built for a phone, not ported to it.** On Android the game is played in portrait with one thumb: you move,
  combat actions fire on their own, and the buttons only show up when they mean something.

## What I built, and how

**Seeded dungeon generation.** A floor is a main path, rooms, side branches, pits and the occasional secret room,
all from one seed, so any run can be replayed exactly. Each sub-system draws from its own random stream: changing
how many rooms there are doesn't change the shape of the main path. Every map goes through a validator that checks
connectivity. If it fails, the generator retries with deterministic sub-seeds, and if everything fails there's a
guaranteed fallback layout. A player never gets a broken floor.

**Enemy movement with flow fields.** Instead of running A* per enemy, a flow field is computed toward the player
once and every enemy just follows it. Groups of goblins stay cheap even on a phone.

**A balance simulator in Python** ([`Tools/balance`](Tools/balance)). It reads the game's real numbers straight
from Unity's YAML assets and C# constants, then plays hundreds of runs per scenario using the game's own formulas:
upgrade offers, equipment drops, tier odds, enemy scaling, resistances. It tells me which upgrade is always picked,
which one is useless, and on which floor the difficulty spikes. A change that would take an evening of playtesting
takes seconds to check.

**A mobile version that needed its own design.** The first Android build was the PC game with bigger buttons, and
it didn't work. Dodge rolls and precise aiming don't survive a thumb. So on the phone, moving is the only thing you
do by hand, attacks and blocks are automatic, and there's a short step-by-step tutorial with no text walls. The
tuning values for mobile live in ScriptableObjects, so I can tweak feel without touching code.

**Performance on a phone.** I profiled garbage collection on device and took per-frame allocations from about
8.8 KB to roughly zero. The HUD no longer rewrites slots that didn't change, and hot paths stopped allocating lists.

**Tests and tooling.** Over 200 EditMode and PlayMode test files, plus editor tools that rebuild scenes, preview
generated maps and dump analytics events to the console.

**Localization.** All game text is in Turkish and English language files. Numbers in text are never typed by hand;
they're filled in from the real values, so a balance change can't leave a tooltip lying.

## The data side

This part grew into a project of its own. I'm keeping a full development log in
[`Docs/Analytics/gelistirme_gunlugu.md`](Docs/Analytics/gelistirme_gunlugu.md) (in Turkish).

```
Unity (Telemetry.Log) ──▶ Firebase Analytics ──▶ BigQuery raw export ──▶ stg_events view ──▶ KPI queries ──▶ Looker Studio
```

1. **Event dictionary first.** Before writing any tracking code, I wrote down every event, its parameters and which
   KPI it feeds ([`Docs/Analytics/olay_sozlugu.md`](Docs/Analytics/olay_sozlugu.md)).
2. **One call in game code.** Gameplay code calls `Telemetry.Log` and doesn't know Firebase exists. Firebase sits in
   its own assembly that's only compiled for mobile, so the PC build ships without it. Firebase's naming limits are
   checked in code, and an analytics error can never crash the game.
3. **BigQuery KPI layer** ([`Tools/analytics`](Tools/analytics)). A staging view flattens the raw GA4 schema into
   plain columns, and ten queries sit on top: DAU, session length, D1/D3/D7 retention, floor funnel, deaths by
   enemy, class comparison, unfinished runs, upgrade pick rate, crafting gold sink and first-day drop-off.

A few things went wrong, and they taught me the most:

- **The first Android build sent zero events.** The SDK was "installed", but when I opened the APK the Firebase
  libraries weren't in it. The Gradle templates had been enabled without saving the setting, the template files were
  read-only so the dependency resolver couldn't write to them, and Gradle 9 couldn't handle the space in my project
  path. Since then I don't trust a pipeline until I've seen the data arrive.
- **I couldn't measure what I wanted to know.** I was logging which upgrade card a player picked, but not what they
  were offered. Without that, "pick rate" is meaningless. The event now carries the full offer.
- **Real data showed tracking bugs before it showed insights.** On the first day, three runs had no end event.
  On Android, closing the app from the task switcher usually skips the quit callback I relied on. Reinstalling the
  game also creates a new player ID, and an old dev build had leaked into the data. Fixing these comes before any
  conclusion.
- **One early signal worth checking:** a player cleared floor 1 twice on low health and died within ten seconds of
  entering floor 2, both times. That's either a health carry-over problem or an enemy waiting at the entrance.

With only a handful of testers, retention numbers mean nothing yet. So I'm running the same KPI layer on Firebase's
public sample data from a real mobile game (15,000 players, 5.7 million events, same export schema), next to my own
game's data. Scale comes from one, ownership of the whole loop from the other.

## What I learned

- Small phases, each tested and committed, are what keep a project this size from collapsing.
- Mobile is a different game. Making the buttons bigger isn't a port.
- Analytics fails silently. Check that the data actually arrives before building anything on top of it.
- Decide the question before designing the event. You can't analyze what you didn't log.
- A simulator finds balance problems that playtesting misses, because it doesn't get lucky.

## Roadmap

- [x] Event dictionary and in-game telemetry
- [x] Firebase on Android, daily export to BigQuery
- [x] SQL KPI layer
- [ ] Fix the tracking gaps found in the first real data
- [ ] KPI analysis on the public game dataset and on my own players, Looker Studio dashboard
- [ ] Balance changes driven by player data, then measure their effect
- [ ] Google Play release

## Project layout

```
Assets/_Project/Scripts/
  Core/         seeds, telemetry, shared utilities
  Generation/   dungeon generator, validator, spawn planning, scrolls
  Gameplay/     player, combat, enemies and bosses, upgrades, equipment
  UI/           menus, HUDs, run screens (PC and mobile layouts)
  World/        run flow, progression, camp
  Analytics/    Firebase sink (mobile only)
  Editor/       scene builders and tools
Assets/_Project/Tests/   EditMode and PlayMode tests
Tools/balance/           Python balance simulator
Tools/analytics/         BigQuery SQL: setup and KPI queries
Docs/Analytics/          event dictionary, development log
```

## Opening the project

- Unity 6 (6000.6), Universal Render Pipeline (2D).
- Install [Git LFS](https://git-lfs.com) before cloning: art, audio and Google packages are stored with LFS.
- The PC build needs nothing else. Firebase is only active in Android and iOS builds.

## Built with

- **Engine:** Unity 6, C#, URP 2D, 2D Pixel Perfect, Cinemachine, Input System, TextMesh Pro, Unity Test Framework, HLSL shaders
- **Data:** Firebase Analytics, BigQuery, SQL, Python, Looker Studio
- **Art, audio and fonts:** characters and enemies made with PixelLab and touched up by hand; Kenney (Tiny Dungeon, sound packs);
  music and sound effects from OpenGameArt; Pixelify Sans, Jacquard 12 and Press Start 2P from Google Fonts
- **Workflow:** Git LFS, Linear, itch.io

---

Made by **Burakhan Altay** · [GitHub](https://github.com/altayburakhan) · [LinkedIn](https://linkedin.com/in/burakhan-altay-371449211)
