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
| Bosses | `BossBehaviour` (moves), `BossPhases` (where a phase ends), `BossProfile`/`BossRoster` (who has which attack in which phase, where the weak spots are), `BossProjectile` (what can be shot down), `BossConstants` (numbers) | Bosses differ by data; the health per level is `WaveTables.BossHealth` |
| Boss news | `BossRun` events (`Appeared`, `Landed`, `PhaseChanged`, `SlamStarted`/`SlamEnded` for every attack, `Hit`, `Staggered`, `Enraged`, `Fell`, `Beaten`) | HUD, camera (`RunFeedback`, `BossFinale`), sound and haptics only listen |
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
- **A boss fight is a choice of where to shoot.** The aim is the only control, so every attack has an answer:

  | Boss | Main attack → answer | Added in phases 2-3 |
  | --- | --- | --- |
  | Butcher | throws barrels in side arcs → shoot one, it flies back into him | Slam → the target while he winds up |
  | Plague Queen | a fan of poison, she is guarded while it flies → shoot down every lump | Brood that guards her → kill all of it before it bites |
  | Iron Jaw | charges behind a shield → the target beside the shield stops him | Slam; in the last phase the shield breaks |

  A good answer opens the boss for `OpenSeconds`: it stands still and every bullet hurts it more. The body
  takes only `BodyDamage` of a bullet, so passive fire wins slower and lets attacks through.
- **A projectile can be hit only while its mark is on it.** It must be `BossProjectile.ClearOfFire` to the side of the
  line of fire, or bullets meant for the body shoot it down for free, and no farther than `BossConstants.ShotReach`
  from the middle, or a narrow phone does not show it. `BossRosterTests` keeps both.
- **The aim assist must know everything the player can shoot.** `Turret.Assist` pulls the barrel to the nearest target
  within 7 degrees. While it knew only enemies, it pulled the aim off a barrel to the boss next to it and nearly
  every shot at a barrel missed. A new thing to shoot goes into `PreferShots`.
- **A phase cannot be skipped.** `BossPhases.Limit` stops any damage at the floor of the phase, and nothing hurts
  the boss while it roars. All damage must go through `Enemy.Hurt`, or the rule is broken.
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

- `{"fast":true,"buy":true,"lastLevel":70,"maxAttempts":8}` — a clean save to level 70 with no drawing.
- `{"levels":[5,15,25],"weapons":["machine_gun","shotgun","rocket"]}` — a tour for a video.
- `{"fast":true,"levels":[5,10],"upgrades":["5/4/2/0","9/8/6/3"]}` — only the bosses, each with the upgrades
  (armor/damage/fire rate/coins) a player has there. It stops after the list and is the quick way to tune them.
- `{"mode":"BossRush"}` / `{"mode":"Daily"}` — one event.
- The result is `autopilot.csv`: level, attempt, won, seconds, health left, kills, coins, bank,
  upgrades, perks. Delete the csv and the save before a clean run.
- An Editor behind other windows on macOS ticks about 15 times a second whatever the frame limit is.
  Calling the internal `EditorApplication.SignalTick` from `EditorApplication.update` made the run
  about six times faster.
- `"precise":true` makes it shoot at the projectiles, the brood and the weak spot of a boss; without it the bot
  fires at the body, like a passive player. Compare both after every change of a boss.
- The bot does not choose gates and has no idea what an attack is, so a person does better. Tune for
  the bot to lose sometimes from level 25 on, and never on levels 1-3.

## Result of the final run

One clean save to level 70, machine gun, first car, no weapons or cars bought, up to 8 tries per level.
`Run, s` is the column `seconds` of `autopilot.csv`: an ordinary level is won at 30 s, a boss level when
the boss falls, a lost run ends earlier.

| Levels | Wins / runs | Win rate | Run, s: mean of all | Won runs, s | HP left, mean | HP left, least | Coins per win | Upgrades A/D/R/C |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1-5 | 5/5 | 100% | 30.9 | 30-35 | 65% | 42% | 200 | 5/4/2/0 |
| 6-10 | 5/5 | 100% | 30.6 | 30-33 | 64% | 47% | 352 | 9/8/5/3 |
| 11-15 | 5/5 | 100% | 31.2 | 30-36 | 70% | 44% | 649 | 12/11/9/7 |
| 16-20 | 5/5 | 100% | 32.2 | 30-41 | 77% | 66% | 973 | 16/14/12/10 |
| 21-25 | 5/5 | 100% | 30.6 | 30-33 | 67% | 27% | 1108 | 18/17/14/12 |
| 26-30 | 5/5 | 100% | 30.4 | 30-32 | 51% | 23% | 1391 | 20/19/16/14 |
| 31-35 | 5/5 | 100% | 30.6 | 30-33 | 77% | 62% | 1639 | 20/20/19/16 |
| 36-40 | 5/5 | 100% | 30.1 | 30 | 58% | 36% | 2005 | 20/20/20/20 |
| 41-45 | 5/5 | 100% | 30.5 | 30-33 | 40% | 13% | 2394 | 20/20/20/20 |
| 46-50 | 5/11 | 45% | 28.4 | 30-35 | 24% | 3% | 2519 | 20/20/20/20 |
| 51-55 | 5/5 | 100% | 29.8 | 29-30 | 65% | 37% | 2591 | 20/20/20/20 |
| 56-60 | 5/5 | 100% | 30.8 | 30-34 | 41% | 2% | 2801 | 20/20/20/20 |
| 61-65 | 5/9 | 56% | 29.2 | 30-32 | 68% | 53% | 3196 | 20/20/20/20 |
| 66-70 | 3/27 | 11% | 24.3 | 30-34 | 24% | 15% | 3310 | 20/20/20/20 |

HP left counts won runs only. The boss comes at 20 s, so the fight is the run without them (goal: 8-14 s).

| Boss level | Run, s | Fight, s | HP left |
| --- | --- | --- | --- |
| 5 | 34.7 | 15 | 77% |
| 10 | 32.8 | 13 | 63% |
| 15 | 36.0 | 16 | 44% |
| 20 | 41.2 | 21 | 66% |
| 25 | 33.1 | 13 | 81% |
| 30 | 32.2 | 12 | 43% |
| 35 | 32.9 | 13 | 67% |
| 40 | 30.4 | 10 | 69% |
| 45 | 32.6 | 13 | 44% |
| 50 | 34.6 | 15 | 66% |
| 55 | 29.0 | 9 | 97% |
| 60 | 33.8 | 14 | 49% |
| 65 | 32.1 | 12 | 67% |
| 70 | 33.9 | 14 | 32% |

- One run per level is little: the boss of 20 took 8-16 s in four earlier runs and 21 s here, because the
  bot picks random gates. Change a number only after several runs of the same level.
- **Levels 51+** take the waves of the last 20 levels in a circle (`WaveCatalog.EndlessLevels`: 51 = 31,
  55 = 35, 70 = 50, 71 = 31), so bosses, hordes and peaks stay in their places. Enemy health goes on
  growing by `ProgressService`; the boss multiplier is never above that of level 50 (`BossRun`).
- Up to 50 the only losses are on 47 (5) and 48 (1), where the bot has nothing more to buy for its first
  car and 20k+ coins lie unspent. A player has a better weapon and car by then.
- **The first car ends at about level 66.** The bot lost all 8 tries on 67 and on 69 with 96k coins
  unspent (it buys no weapons and no cars). How far the best car and weapon go is not measured.
- The bot is better than a new player, so its win rate says nothing about the target of 65-80%: watch
  `HP left` here and check the win rate on real players.
- All upgrades of the first car are full on level 40, not on 80-100 as the design says: there are
  three times more kills than it counted on. Weapons (16k) and cars (30k and their upgrades) are the sinks
  that are left. If soft launch shows a lack of goals, lower `coinsPerKill` (3).
- Two things made the difference: `enemyHealthPerLevelSquared` (0.002, stops at step
  `enemyHealthSquaredSteps` = 32, or level 48 becomes a wall) and that ordinary fire does not break an attack:
  only damage to the weak spot counts for `BossConstants.BreakShare`.

## Adding more

- **Enemy:** an `EnemyAbility`, a step in `RunKindsBuilder`, a pool size, a row in `WaveTables`.
- **Biome:** an asset in `BiomeBuilder` (road, props, sky, dust, music), a `BiomeRule` if it has a
  rule, and its place in `BiomeCatalog`.
- **Boss:** a `BossProfile` in `BossRoster` (attacks per phase, at least two weak points), a model step. A new
  `BossAttack` also needs its answer in `BossBehaviour` and its hint in `BossHud.Answer`.
- **Weapon or car:** an item in `LoadoutBuilder`; `LoadoutService` and the Look screen take it from the config.
- **Sound:** a function in `Tools/make_run_sounds.py`, a `SoundId` at the END of the enum, a line in
  `ConfigBuilder.FillSoundConfig`, a line in `Docs/Audio/CREDITS.md`.

## Cost

One epic of 12 steps, several runs. The most expensive parts: looking at videos (make one contact
sheet, not single frames) and rebuilding scenes (about 50 s each, so collect several changes first).
