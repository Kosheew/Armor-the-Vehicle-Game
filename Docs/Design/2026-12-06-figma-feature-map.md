# Figma "Screens" -> feature map and proposed tasks (2026-12-06)

## 0. Source and limits
- Figma file "Armor-the-Vehicle — Casual UI", page "Screens" (node 2:50). Figma tools were NOT available in this session.
- Source used: exported PNGs, `Docs/Screens/*.png` (10 base screens) and `Docs/Screens/v2/*.png` (13 v2 screens) = 23 PNGs. Base screens loading, main_menu, garage, gameplay, pause were not opened one by one (known as already built). Frames that exist only in Figma and were never exported may be missing, and so are the 18 `sl1 /` frames (T-046).
- Compared with: TASKS.md (T-010..T-046), `2026-12-06-soft-launch-1-spec.md` (T-018, authoritative for economy), `Docs/MONETIZATION_PLAN.md`, class names under `Assets/Game/Scripts`.
- Soft launch #1 = Android only, coins only, gate D1 >= 35%. Everything monetisation/meta beyond that is Phase D.

## 1. Screen inventory
Status: CODE = exists in the project, PLAN = covered by T-xxx, NEW = no code and no task.

| # | Screen / popup | Feature it implies | Status |
| --- | --- | --- | --- |
| 1 | loading | Boot / load | CODE (LoadingScreen) |
| 2 | main_menu, main_menu_hard | Play, Garage, daily button, difficulty badge, settings | CODE (MainMenuScreen, DifficultyBadge) |
| 3 | garage, garage_upgraded | 4 upgrades (Damage, FireRate, Armor, CoinBonus) | CODE (GarageScreen, UpgradeRow); costs in the PNG (1025/1367/854/2050 at LV7) follow the old x1.42 curve, T-018 uses x1.18 |
| 4 | gameplay, gameplay_upgraded | HUD: timer, safe-zone bar, armor bar, coins, pause, aim hint | CODE (HudScreen); old style, needs T-020 additions (perk row, boss bar) |
| 5 | pause | Pause | CODE (settings popup / pause) |
| 6 | win | Win, coins, AD CLAIM X2, next level, home | CODE (WinOverlay); x2 ad = PLAN T-035 (double_reward) |
| 7 | wrecked | Fail, survived n/30 s, AD REVIVE, retry, home | CODE (OutOfArmorPopup); revive ad = PLAN T-035 |
| 8 | v2 main_menu_v2 | Menu with currencies (coins + gems), side buttons NO ADS / OFFER / WAR CHEST / DAILY / SPIN / TASKS, WIN CHEST bar, bottom nav SHOP / GARAGE / BATTLE / ROAD / RANKS, banner | Partly CODE (coins, play, garage, daily, settings); the rest NEW |
| 9 | v2 skill_choice_overlay | "LEVEL UP" overlay, 3 cards, PICK, REROLL (video), TAKE ALL 3 (video) | PLAN, replaced by perk gates (T-025, T-024 done); see conflict C3 |
| 10 | v2 road_map_screen | Zombie Highway: area 2, nodes 11-17, boss at 15, stars, locks, area chest | NEW (Phase D "chapter strip") |
| 11 | v2 shop_screen | Starter bundle, No Ads, free +100 video, coin packs 2k/12k/30k, gem packs 80/500/1200 | NEW (Phase D) |
| 12 | v2 daily_tasks_popup | 4 daily tasks, points bar with 3 gift milestones, reset timer | NEW (later) |
| 13 | v2 lucky_wheel_screen | 8 segments, 1 free spin/day, SPIN AGAIN video (3/day) | NEW (later, alternative to chest) |
| 14 | v2 daily_reward_popup | 7-day gift strip, CLAIM, CLAIM X2 (video) | Basic CODE (daily button +50, ProgressService.TryClaimDaily, MetaConfig.dailyRewards = 50..300, differs from T-018); popup NEW |
| 15 | v2 war_chest_popup | Safe filled by wins (2160/3000), break for $2.99 | NEW (later) |
| 16 | v2 chest_reward_overlay | Reward reveal, CLAIM, CLAIM X2 (video) | NEW (Phase D, needed by chest) |
| 17 | v2 leaderboard_screen | Weekly league by kills, podium, promotion | NEW (later, needs backend) |
| 18 | v2 season_pass_screen | 5+ tiers free/premium, $5.99, days left | NEW (later, P2) |
| 19 | v2 starter_offer_popup | Starter Pack $2.99, timer, "-80%", crossed-out $14.99 | NEW (Phase D); honesty rules apply |
| 20 | v2 no_ads_popup | Remove Ads $4.99, restore purchases | NEW (Phase D) |

Counts: 23 PNGs = 10 base + 13 v2; 20 distinct screens/popups after merging variants (hard/upgraded). In code: 7. Planned: 3 (win/wrecked/perk gates changes, boss HUD). New: 11.

## 2. Feature list

### Core loop
| Feature | Priority | Design |
| --- | --- | --- |
| Run: drive, aim, kill, timer, win/fail | Soft launch #1 (CODE) | As is. Waves data-driven (T-022), boss every 5th level (T-027). |
| Perk gates (replaces "Level Up" overlay) | Soft launch #1 (T-024/T-025) | 3 choice moments per run, shoot 2-3 gates, 10 perks, reroll rewarded 1 per run from level 4. |
| Boss, Exploder, Spitter, FTUE | Soft launch #1 (T-026/27/28) | Per T-018. |
| Restyle HUD, win, wrecked, garage to "Steel & Hazard" v2 | Soft launch #1, low risk | Visual only, same logic. Do it together with the T-020/T-045 additions so screens are touched once. |
| Bombs / medkit consumables | Later (not in T-018) | New items with no definition. Do not add before a retention reason exists. |

### Meta / progression
| Feature | Priority | Design |
| --- | --- | --- |
| Garage upgrades | Soft launch #1 (CODE) | T-018: baseCost 40/50/70/100, growth 1.18, max level 20. |
| Daily gift popup (7-day strip) | Soft launch #1 | Replace the single button with a strip popup. Values 80/120/160/200/260/340/500 coins (T-018), no gems/chests. Streak resets after a missed day, last day repeats. Claim x2 via rewarded `daily_x2`. Unlocked from level 2. |
| Chapter strip (road) | Phase D | Instead of the map: levels in chapters of 10 with boss on 5 and 10, progress bar and a chapter reward. No stars at first. |
| Win chest bar (3/5 wins) | Phase D, one random-reward system only | Pick chest OR wheel (see decision D4). Recommend chest: fills by wins, opens on the win screen, reward is coins only until gems exist. |
| Daily tasks + points | Later (after D7 >= 10%) | 3-4 tasks (kills, wins, upgrade, watch videos), points bar with 3 milestones. Rewards in coins. |
| Lucky wheel | Later, not with chest | 1 free spin/day, SPIN AGAIN rewarded (3/day), odds visible. |

### Economy
| Feature | Priority | Design |
| --- | --- | --- |
| Soft currency (coins) | Soft launch #1 | T-018 numbers: coinsPerKill 3, winReward 80 + 10/level, reviveCost 100, boss x1.5 on win part, full upgrade about 38k. Keys via T-032. |
| Hard currency (gems) | Later, NOT soft launch #1 | Every v2 screen shows gems; T-018 says no gems. Introduce only with the shop, as a premium sink (skip-upgrade, revive). Needs a separate economy pass (analyst + economy agent). |
| Free coins +100 (video, 5/day) and free upgrade (3/day) | Soft launch #1 | Placements `free_coins` and `free_upgrade` from MONETIZATION_PLAN. `free_upgrade` is in T-035; `free_coins` and `daily_x2` are not, see tasks. |

### Monetisation
| Feature | Priority | Design |
| --- | --- | --- |
| Rewarded: revive, double reward, reroll perk | Soft launch #1 (T-035) | As planned. |
| Interstitial from level 5 | Soft launch #1 (T-036) | 90 s cooldown, 60 s after rewarded, never before revive. |
| Banner on main menu (v2) | Not planned | Recommend no banner in soft launch #1 (hurts first impression and D1). |
| IAP service + restore | Phase D | Unity IAP + receipt check, Restore purchases button (needed for iOS). |
| No Ads $4.99 | Phase D | Removes interstitial and banner. Rewarded stays optional. |
| Starter Pack $2.99 | Phase D | One time, real 24h timer saved in save data. Contents in coins only until gems exist (v2 shows 5000 coins, 80 gems, 2 chests, 24h no ads, 5 bombs; trim to coins + chest). |
| Coin packs | Phase D | $0.99 / $4.99 / $9.99 = 2k / 12k / 30k (MONETIZATION_PLAN). 38k full-upgrade curve means the 30k pack is nearly the whole progression: revisit sizes after soft launch data. |
| War Chest $2.99 | Later | Safe filled by wins, paid break. Skip until the chest/coin economy is proven. |
| Season Pass $5.99 | Later (P2) | Needs live content calendar. Not before D30 data. |

### Retention / LiveOps and social
| Feature | Priority | Design |
| --- | --- | --- |
| Daily streak | Soft launch #1 | See daily gift. |
| Daily offer slot / OFFER badge | Phase D | One rotating offer max, honest timer. |
| Weekly league / leaderboard | Later | Needs backend and anti-cheat, fake players are a trust risk. Do not build before D7 data. |
| Firebase Remote Config for rewards | Soft launch #1 (T-032) | `econ_daily_rewards` key already planned. |

### Conflicts with T-018 and MONETIZATION_PLAN (flagged)
- C1 Gems appear on most v2 screens; T-018 = coins only. Resolution: hide gems in the soft launch #1 build.
- C2 Daily values: Figma 50/75/gems/125/chest/gems/mega chest; code 50..300; T-018 80..500 coins. Use T-018.
- C3 skill_choice_overlay (waves 2/5, Common/Epic/Legend, bombs, TAKE ALL 3) vs T-018/T-025 gates with 10 named perks and Common/Uncommon/Rare. Use T-018; do not build the overlay.
- C4 "-80%" and crossed-out $14.99 on the Starter Pack: only allowed if the full price is really sold or the claim is dropped (offer honesty rules).
- C5 War chest and coin packs change the coin curve (38k full upgrade).
- C6 Bombs/medkit/chests appear as rewards but have no definition.
- C7 Old-style screens differ from v2 style.
- C8 Garage PNG costs follow the old curve (x1.42), not x1.18.

## 3. Proposed new tasks
Only new work; T-010..T-046 are not repeated. Phase D tasks must not start before the D1 >= 35% gate.

Soft launch #1:
- [ ] T-NEW-1 Daily gift popup: 7-day strip, streak, claim, T-018 values from Remote Config key `econ_daily_rewards` · @developer-middle · $1.50 · after T-032
  - size: M — UI over the existing ProgressService daily logic; change MetaConfig.dailyRewards defaults to 80/120/160/200/260/340/500; no new save keys beyond existing lastDailyDay/dailyStreak
  - reward is plain coins; the x2 video part is a separate task (T-NEW-2)
- [ ] T-NEW-2 Rewarded placements `daily_x2` and `free_coins` (+100, 5/day) with caps and not-ready states · @developer-senior · $1.50 · after T-035, T-NEW-1
  - size: L — grants coins and daily caps saved per day (money and saves rule); reuses the T-035 pattern
- [ ] T-NEW-3 Restyle spec: HUD, win, wrecked, garage, pause in "Steel & Hazard" v2 style, merged with T-020/T-045 additions · @designer · $0.50 · after T-046
  - one page of changes per screen, colors/fonts/sizes from the v2 PNGs; no new logic
- [ ] T-NEW-4 Apply the restyle to HUD, win, wrecked, garage, pause in Unity · @developer-middle · $2.00 · after T-NEW-3, T-025, T-027
  - size: M — visual work in the Editor builders only, no logic change; hide gem counters
- [ ] T-NEW-5 Sounds for the daily popup, claim, coin count-up, UI taps in the new style · @sound-designer · $0.50 · after T-NEW-1
  - CC0 or generated; update Docs/Audio/CREDITS.md
- [ ] T-NEW-6 Analytics events for meta: daily_gift_view, daily_gift_claim (day, x2), free_coins_claim · @analyst · $0.50 · after T-021
  - extend Docs/Analytics/2026-12-06-event-plan.md; names and params only, no code
- [ ] T-NEW-7 EditMode tests: daily streak (reset after a missed day, last day repeats), daily/free_coins caps, T-018 default values · @tester · $1.00 · after T-NEW-2

Phase D (start only after the gate):
- [ ] T-NEW-8 Shop, offers and chest UI spec (v2 style): shop, No Ads, Starter Pack, chest reveal, chapter strip, honest-timer and odds rules · @designer · $1.00 · after T-046
  - coins only; gems and "-80%" excluded until decisions D1 and D6 are answered
- [ ] T-NEW-9 IAP service: Unity IAP, products No Ads / Starter / 2-3 coin packs, receipt check, Restore purchases, entitlement saved · @developer-senior · $3.50 · after T-NEW-8
  - size: L — IAP SDK, money, saves; save-system skill for new keys; callbacks on main thread
- [ ] T-NEW-10 Shop screen + No Ads popup + Starter Pack popup with real timer from save data · @developer-middle · $2.50 · after T-NEW-9
  - size: M — UI over the IAP service; Starter timer stored as an absolute end time, ends the offer for real
- [ ] T-NEW-11 Win chest: fill by wins, open on the win screen, reward table in Remote Config (coins only) · @developer-senior · $2.50 · after T-NEW-8, T-032
  - size: L — random rewards and saves (money rule); odds shown to the player
- [ ] T-NEW-12 Chest reveal animation and coin burst (DOTween, no Spine runtime) · @animator · $0.80 · after T-NEW-11
- [ ] T-NEW-13 Chapter plan for levels 1-30 (chapters of 10, boss at 5/10, chapter reward points) and chapter strip rules · @level-designer · $0.60 · after T-023
  - feeds the strip UI; no new levels, only grouping and pacing notes in Docs/Design/waves-1-30.md
- [ ] T-NEW-14 Chapter strip screen replacing the level number on the menu · @developer-middle · $1.50 · after T-NEW-13, T-NEW-8
  - size: M — reads ProgressService level, no saves beyond what exists
- [ ] T-NEW-15 Sounds for shop purchase, chest open, chapter complete · @sound-designer · $0.50 · after T-NEW-11
- [ ] T-NEW-16 Analytics events for shop, IAP, offers, chest, chapter and the Phase D A/B test (Starter at level 3 vs level 8) · @analyst · $0.50 · after T-NEW-8
- [ ] T-NEW-17 EditMode tests: offer expiry, IAP entitlement restore, chest odds sum and reward caps · @tester · $1.50 · after T-NEW-10, T-NEW-11

Not tasked (deliberately): gems, wheel, daily tasks, war chest, league, season pass, bombs/medkit, banner. Revisit after D7 >= 10% and >= 4 rewarded per DAU.

Total: 17 proposed tasks (7 soft launch #1, 10 Phase D).

## 4. Open decisions for the human (max 6)
- D1 Gems in the first build? Recommend NO: coins only until D1 >= 35% (matches T-018); hide gem counters and the gem tab in v2 screens.
- D2 Perk UI: Figma "Level Up" overlay or T-018 world gates? Recommend gates (T-025); redraw the Figma overlay as a gate toast so the CPI videos and the game match.
- D3 Daily values: Figma (50/75/.../chests) or T-018 (80..500 coins)? Recommend T-018, tunable by Remote Config; chests and gems only after Phase D.
- D4 One random-reward system in Phase D: chest or wheel? Recommend the win chest (fits the win screen, fewer screens); the wheel stays out until the chest proves useful.
- D5 Restyle old screens (HUD, win, wrecked, garage) to v2 now? Recommend yes, but only after T-025/T-027 so each screen is built once and CPI art stays consistent.
- D6 Keep "-80%" and the crossed-out $14.99 on the Starter Pack? Recommend drop both: show real value ("x3 coins") and a real timer, to follow the offer honesty rules and store policy.
