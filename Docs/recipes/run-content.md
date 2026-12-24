# Recipe: run content (T-094)

Everything that happens between "Play" and the win screen: shooting feel, five biomes with their own
rule, new enemies, three bosses, perk gates, weapons, cars, looks, two events, economy and sound.

## How it is put together

| Layer | Where | Rule |
| --- | --- | --- |
| Waves | `Editor/WaveTables.cs` → `Resources/Configs` (`ConfigBuilder.FillWaves`) | Edit the table, never the assets: the next build overwrites them |
| Biomes | `Editor/BiomeBuilder.cs` → `Configs/Biomes/*.asset`, read by `BiomeCatalog.Get(level)` | 10 levels each, then a mix that changes every 5 |
| Biome rule | `BiomeRule` + small components of `Gameplay/World` and `Car/CarInBiome.cs` | One new thing per biome: barrels, ice drift, darkness, fires |
| Enemies | `EnemyAbility` subclasses in `Gameplay/Enemies`, built by `RunKindsBuilder`, `ExplosiveKindsBuilder` | A new kind is one ability, one prefab step and one row in the waves |
| Bosses | `BossBehaviour` (moves), `BossProfile`/`BossRoster` (who has which), `BossConstants` (numbers) | Bosses differ by data; the health per level is `WaveTables.BossHealth` |
| Boss news | `BossRun` events (`Appeared`, `SlamStarted`, `Staggered`, `Enraged`, `Fell`, `Beaten`) | HUD, camera, sound and haptics only listen |
| Weapons, cars, paints, trails | `Meta/Loadout/*Item`, `LoadoutConfig`, `LoadoutService`; `Gameplay/Combat/Turret`, `Gameplay/Car/CarKit` | Numbers in the config, `LoadoutBuilder` makes models and assets |
| Perks | `PerkConfig`, `PerkService`, `PerkGates` | Gates never offer what the weapon cannot use |
| Events | `Meta/Events/RunEventsService`, `RunMode`, `GameLaunch.Mode`, `UI/Hub/RunEventPopup` | Same Game scene, other waves and rewards |
| Economy | defaults of `Meta/MetaConfig.cs`; `ConfigBuilder.FillEconomy` writes them to the asset | Two tests hold the curve: 38k for everything, 140/255/345 per run |
| Difficulty | `ProgressService.BuildModifiers` | One step per level, +2 on x5, +4 on x10 |
| Sound | `SoundId`, `SoundConfig`, `PooledFx.sound`, `BiomeConfig.music`; files from `Tools/make_run_sounds.py` | An effect that flies out of the pool brings its own sound |

Everything visible is made by `ArmorRushBuilder.Build` and then `RunContentBuilder.BuildAll`
(in this order: the first one rebuilds the scenes, the second puts the content in).

## Decisions worth keeping

- **The car stands, the road moves.** Speed is shown by the road, dust, posts and the camera. Enemies
  come from +Z, so all the pacing is in the spawner.
- **A boss is tuned by the length of the fight, not by health.** The goal is 8-14 s with the upgrades
  a player has on that level; `WaveTables.BossHealth` is changed until the automatic run shows it.
- **`Fell` is not `Beaten`.** In Boss Rush every boss falls, only the last one ends the run. The win
  listens to `Beaten`, perks and coins to `Fell`.
- **A weapon is a different way to shoot, not more damage.** Shotgun: near and wide. Rocket: slow and
  in a circle. The machine gun stays the best against one target.
- **A new car starts with its own upgrades** (`CarUpgrades` in the save), 1.5 times dearer. That is
  the coin sink after the first car is full.
- **Paints and trails have no stats.** The owner's rule.
- **Events never touch campaign progress.** They pay coins once a day / a weekend.

## Pitfalls

- **Tint through a `MaterialPropertyBlock`** (`BodyTint`): flash, freeze, rage and boss colour share
  one renderer. One class owns the block, the others only ask it.
- **Pooled things keep their state.** Reset flags, age, colour and scale in `OnSpawned`, not in `Awake`.
- **A new element of a serialized array copies the previous one.** Seven new kinds inherited a "look of"
  number and all wore the Brute's body. A builder sets every field, and `BossRosterTests` checks that
  each kind has its own body and corpse.
- **Shot sound under many hits.** Every new sound has `minInterval`; without it ten shotgun pellets
  play ten sounds in one frame.
- **`exec` answers "timed out after 5000ms"** and still finishes; look at the time of `Game.unity`.
- **`errors` shows old errors** of the Editor log. A second `compile` that answers "up_to_date" is the proof.

## Checking the balance without hands

`Recordings/AutoPilot/autopilot.json` turns on `AutoPilot` (Editor only, own save file). It aims with
an error of 3 degrees, picks random gates and always buys the cheapest upgrade.

- `{"fast":true,"buy":true,"lastLevel":50,"maxAttempts":8}` — a clean save to level 50 with no drawing.
- `{"levels":[5,15,25],"weapons":["machine_gun","shotgun","rocket"]}` — a tour for a video.
- `{"mode":"BossRush"}` / `{"mode":"Daily"}` — one event.
- The result is `autopilot.csv`: level, attempt, won, seconds, health left, kills, coins, bank,
  upgrades, perks. Delete the csv and the save before a clean run.
- An Editor behind other windows on macOS ticks about 15 times a second whatever the frame limit is.
  Calling the internal `EditorApplication.SignalTick` from `EditorApplication.update` made the run
  about six times faster.
- The bot does not aim at a weak spot and does not choose gates, so a person does better. Tune for
  the bot to lose sometimes from level 25 on, and never on levels 1-3.

## Result of the final run

Clean save, machine gun, first car, no weapons or cars bought. Levels 20 and 50 were played three
times on their own after the last change (boss of 20: health 1.8 → 2.3), with the upgrades of the run.

| Levels | Wins / runs | Win rate | HP left, mean | HP left, least | Coins per win | Upgrades A/D/R/C |
| --- | --- | --- | --- | --- | --- | --- |
| 1-5 | 5/5 | 100% | 55% | 29% | 201 | 5/4/2/0 |
| 6-10 | 5/5 | 100% | 56% | 25% | 341 | 9/8/5/3 |
| 11-15 | 5/5 | 100% | 70% | 51% | 627 | 12/11/9/6 |
| 16-20 | 7/7 | 100% | 74% | 48% | 953 | 15/14/12/10 |
| 21-25 | 5/5 | 100% | 59% | 37% | 1105 | 18/16/14/12 |
| 26-30 | 5/5 | 100% | 59% | 46% | 1383 | 20/18/16/14 |
| 31-35 | 5/5 | 100% | 59% | 18% | 1552 | 20/20/19/16 |
| 36-40 | 5/5 | 100% | 52% | 25% | 1967 | 20/20/20/20 |
| 41-45 | 5/5 | 100% | 26% | 8% | 2309 | 20/20/20/20 |
| 46-50 | 7/12 | 58% | 28% | 4% | 2613 | 20/20/20/20 |

| Boss level | Fight, s | HP left |
| --- | --- | --- |
| 5 | 13 | 71% |
| 10 | 15 | 45% |
| 15 | 13 | 51% |
| 20 | 16/8/15 | 66%/91%/55% |
| 25 | 10 | 66% |
| 30 | 15 | 49% |
| 35 | 10 | 88% |
| 40 | 13 | 58% |
| 45 | 15 | 40% |
| 50 | 17/12/22 | 7%/43%/17% |

- No wall: the only losses are on 47-49 (1-2 each), where the bot has nothing more to buy for its first car
  and 20k+ coins lie unspent. A player has a better weapon and car by then.
- The bot is better than a new player, so its win rate says nothing about the target of 65-80%: watch
  `HP left` here and check the win rate on real players.
- All upgrades of the first car are full on level 40, not on 80-100 as the design says: there are
  three times more kills than it counted on. Weapons (16k) and cars (30k and their upgrades) are the sinks
  that are left. If soft launch shows a lack of goals, lower `coinsPerKill` (3).
- Two things made the difference: `enemyHealthPerLevelSquared` (0.002, stops at step
  `enemyHealthSquaredSteps` = 32, or level 48 becomes a wall) and `BossConstants.StaggerShare`
  (0.08 → 0.13: with 8% every slam was cancelled by ordinary fire and bosses did no harm).

## Adding more

- **Enemy:** an `EnemyAbility`, a step in `RunKindsBuilder`, a pool size, a row in `WaveTables`.
- **Biome:** an asset in `BiomeBuilder` (road, props, sky, dust, music), a `BiomeRule` if it has a
  rule, and its place in `BiomeCatalog`.
- **Boss:** a `BossProfile` in `BossRoster` with moves from the list, a model step, a name in the HUD.
- **Weapon or car:** an item in `LoadoutBuilder`; `LoadoutService` and the Look screen take it from the config.
- **Sound:** a function in `Tools/make_run_sounds.py`, a `SoundId` at the END of the enum, a line in
  `ConfigBuilder.FillSoundConfig`, a line in `Docs/Audio/CREDITS.md`.

## Cost

One epic of 12 steps, several runs. The most expensive parts: looking at videos (make one contact
sheet, not single frames) and rebuilding scenes (about 50 s each, so collect several changes first).
