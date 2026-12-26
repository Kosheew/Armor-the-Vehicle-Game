# Recipe: hub navigation and meta screens (T-091)

Shop, win chest, Lucky Spin, daily tasks, leagues, road map, season pass, starter / No Ads popups:
built from Figma v5 one to one, with real logic, a versioned save and simulated money.

## How it is put together

| Layer | Where | Rule |
| --- | --- | --- |
| Numbers | `Resources/Configs/{Chest,DailyTasks,Pass,Rank,Road,Shop,Wheel}Config.asset`, written by `Editor/MetaConfigBuilder.cs` | No economy number in code that a designer may want to change |
| Rules | `Scripts/Meta/*/…Rules.cs` | Pure static functions, covered by EditMode tests |
| Services | `Scripts/Meta/*/…Service.cs` | One per feature: reads config and save, changes the save, raises an event |
| Rewards | `Meta/Rewards/RewardService.cs` | The only place that gives coins and chests |
| After a run | `Meta/RunMetaService.cs` | One entry: chest progress, rank points, stars, tasks, pass points |
| Time | `Meta/MetaClock.cs` | Never goes back, so moving the phone clock back gives nothing |
| Money | `Services/Store/IStore.cs`, `Services/Ads/IRewardedAds.cs` | Real SDKs replace the binding in `ServicesInstaller`, screens do not change |
| Save | `SaveData` v2, `SaveMigration`, `SaveService` | New fields only; v1 opens without loss |
| Screens | `UI/Hub/*` on `MetaView`; `MetaUI` opens, closes and queues them | One coordinator, one open screen |
| Reward show | `UI/Hub/RewardSequence.cs`, `RewardShow`, `RewardProp`, `RewardBurst` | Chest, wheel and win use the same idle → burst → claim show |

## From Figma to a scene

1. `node Tools/figma_layout/export.mjs` saves a frame as `Tools/figma_layout/<screen>.json`
   (boxes, fonts, colours) and cuts sprites that uGUI cannot draw.
2. `Editor/FigmaScreen` + `FigmaNode` + `UIKit` turn the JSON into uGUI at the frame's own coordinates.
3. `HubNavBuilder`, `MetaScreensBuilder`, `ProgressScreensBuilder`, `RoadMapBuilder`,
   `RewardSequenceBuilder` pick nodes by name and wire them to the components.
4. `ArmorRushBuilder.Build` rebuilds all scenes. Never edit a scene by hand: the next build drops it.
5. Compare a 1179x2556 capture with the frame's PNG side by side; the limit is 4 px.

## Decisions worth keeping

- **Give first, show later.** The reward is in the save before its animation starts. Killing the app
  during a chest or a spin loses nothing, and the show can be skipped by a tap.
- **Purchases are given by transaction id.** The id is saved together with the goods, so a store that
  reports the same transaction again gives nothing twice.
- **The store is off in a release build.** `SimulatedStore.IsReady` is true only in the Editor and in a
  Development Build. Otherwise buy buttons are inactive.
- **Odds are visible** behind the `i` button of the win chest and the starter bundle: both stores ask
  for it. Texts read the config, so they cannot disagree with the real weights.
- **Leagues are local.** Bots have a fixed weekly score grown by the clock; no server.
- **Rank points are paid once per level**, a replay gives stars and half of the coins.

## Pitfalls

- **A popup asked for during a transition is lost.** `MetaUI.Open` refuses while the flow is busy, but
  the news was already marked as seen. `MenuShown` now only sets a flag and `Update` shows the news when
  nothing is busy. Mark as seen only when the window is really open.
- **Header under a notch.** A plate drawn from the safe area leaves a gap above it on tall notches.
  `MetaKit.Roof` adds a strip of the same colour above the plate.
- **Texts longer than in Figma** ("5 left today", odds) need their own room: `MetaKit.Room`. Check with
  the longest real value, not with the one in the frame.
- **`exec …Build` answers "timed out after 5000ms"** and still finishes. Look at the time of `Game.unity`.
- **Unity rewrites files on open** (materials, prefabs, `TimeManager.asset`, Zenject csproj metas).
  Restore them before the commit, never `git add -A`.
- **The recorder is slower than real time**: 30 game frames may take 3–4 s. A scripted run that waits
  real seconds gives a squeezed video. Count `Time.captureDeltaTime` per frame. Animations on unscaled
  time look faster in such a video than in the game.
- **Risky rules have tests**: `SaveMigration`, double claims, day change, clock moved back,
  repeated transaction. These are the tests to copy first for a new feature.

## The live 3D menu and garage (T-099)

The menu, the garage and the fight are one place in `Game.unity`. There is no drawn car and no 2D shutter:
the player's own car drives between the road and the lift, and one camera goes with it.

| Part | Where | Rule |
| --- | --- | --- |
| The garage | `Editor/GarageBuilder.cs` -> `GarageStage` | Child of `Ground`: it stays behind when the run starts and sleeps at the first wrap of the road |
| The way | `Gameplay/World/GaragePath.cs` | Straight, quarter turn, straight. The car backs in and leaves nose first on the same line; tested in `GaragePathTests` |
| The drive | `Gameplay/Car/GarageDrive.cs` | A plain class ticked by `GameController` just before the camera; `IsBusy` locks every button through `UIRoot.IsBusy` |
| The camera | `Gameplay/World/CameraRig.cs` | Shots `Menu`, `Garage`, `Look`, `Chase` are orbits around the car, so any two of them join without a cut |
| Life | `CarWheels`, `DriveFx`, `CarInBiome.Lights` | Wheels turn by metres driven, dust follows the car, headlights are on during a drive |
| Finger | `UI/CarTurner.cs` | A clear picture behind the screen; it turns the car and the lift |

- A drive takes `GarageDrive.Seconds` (1.35 s). A tap makes the drive and the camera 2.6 times faster together.
- PLAY in the garage is one move: lift down, out of the gate, and the road starts at full speed (`rolling`).
- GARAGE after a lost run reloads the scene and opens it with `PutInGarage` + `Cut(Garage)`, no drive.
- Upgrades, weapon and paint need no preview copy: `CarKit.Apply` changes the only car there is.

Pitfalls:

- **Things of the road in the yard.** The garage stands over the seam of two calm tiles. `RoadTiles` leaves
  rails, kerbs and bushes out there (`InYard`, `Edges`); new roadside things of look 0 must do the same.
- **A light near the gate burns a white spot on it.** The glow is on only while the gate is nearly open.
- **Order in the frame.** The drive moves the car first, the camera ticks after it. The other way round the
  car trembles in the picture.
- **Unscaled time with a cap** (0.05 s): a long frame must not swallow a drive.
- **Pictures on 3:4.** A wide screen shows more to the sides, not below: check the car against the cards there.

## Adding one more meta feature

1. Config class + asset in `MetaConfigBuilder`, rules class, service, tests.
2. Save fields with safe defaults in `SaveData`; a migration step only when an old value changes meaning.
3. Give rewards through `RewardService`; feed it from `RunMetaService` when it depends on a run.
4. Screen: export JSON, builder, `MetaView` subclass, entry in `HubNav`, register it in `MetaUI`.
5. Check: v1 save, 9:16 / 9:21 / 3:4, a tap through the whole loop with no errors in the log.

## Real SDKs later

- Unity IAP: implement `IStore`, bind it in `ServicesInstaller`, take the shown price from the store.
  Confirm a transaction only after the save. Product ids are in `ShopConfig`.
- Rewarded ads: implement `IRewardedAds`. Placements: claim x2, extra spin, free coins, pass points.

## Cost

One epic of 12 steps, several runs, each resumed from the commits of the previous one.
Tokens were not measured in the run; see the hub's usage page. The most expensive part was comparing
pictures: make one sheet "Figma | game" per pair of screens instead of opening captures one by one.
