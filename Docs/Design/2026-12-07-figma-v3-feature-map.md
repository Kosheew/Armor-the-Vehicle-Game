# Figma v3 snapshot -> comparison with the game -> feature map (T-065)

Date: 2026-12-07. File `hQyYYpibeteMZupj24EZd5` ("Armor the Vehicle — Casual UI"), page Screens (2:50).

## 0. Source and method
- MCP `figma-desktop` did not connect (ECONNREFUSED). Used the studio bridge instead: `tools/figma.mjs` (`tree`, `export`, scale 0.5, so PNGs are 590x1278).
- The page has exactly 13 frames `v2 / ...` plus 13 text notes. No `sl1 /` frames and no base-screen frames (loading, garage, HUD, win, wrecked, pause) exist on this page: they are only in `Docs/Screens/*.png`.
- Snapshot: `Docs/Screens/v3/` = 13 PNGs, one per frame. Names match v2 without the `_v2` suffix, except `main_menu.png`.
- Check against `Docs/Screens/v2/`: main_menu v3 is visually identical to main_menu_v2. The set of frames and the notes are the same, so **Figma did not change since the v2 export**; v3 is a fresh, lower-resolution copy and the source of truth.

## 1. Frame -> game status
Status of the game after ATV-47 (daily gift) and ATV-50 (restyle, commit 5f808fa on feature/ATV-50-restyle, not merged).

| Figma frame | In the game now | Task / gap |
| --- | --- | --- |
| main_menu | Restyled menu: coins, settings, logo, Garage card, Daily card, LEVEL button, HARD tag. Missing: gems (hidden by D1), side buttons NO ADS / OFFER / WAR CHEST / SPIN / TASKS, WIN CHEST bar, bottom nav SHOP/GARAGE/BATTLE/ROAD/RANKS, banner | Bottom nav + side buttons are new (see F1) |
| shop_screen | none | T-056 (after T-055) |
| starter_offer_popup | none | T-056 |
| no_ads_popup | none | T-056 |
| daily_reward_popup | Built (DailyGiftPopup, 7 days, claim). Frame/colours deviate, fix in T-050 | T-050 done by restyle; CLAIM X2 needs T-035 pattern |
| daily_tasks_popup | none | T-071 (after T-069) |
| lucky_wheel_screen | none | T-069/T-070 design, build tasks follow |
| war_chest_popup | none | Skipped in T-068 (no War Chest) |
| skill_choice_overlay | none by decision (perk gates T-025) | Not built (C3) |
| road_map_screen | none | T-059 plan done, T-060 strip |
| leaderboard_screen | none | T-072 (ranks) |
| season_pass_screen | none | Not tasked (P2) |
| chest_reward_overlay | none | T-057 (win chest) |

Count: 13 frames, 1 built in full (daily), 1 partly (menu), 11 not built; 2 of those are deliberately dropped (skill_choice, war_chest), 1 deferred (season pass).

## 2. Feature map (one line each, priority by the human rule "restyle first, new screens as prefabs, visible result")
1. **Restyle of existing screens** — done (ATV-50). Remaining: merge and compare with Figma main_menu and daily_reward (T-066).
2. **Hub navigation** (bottom nav bar + side button column) — the thing that makes every new screen reachable. Not tasked yet. Prefab `BottomNav` + `SideButton`, buttons for unbuilt screens show a lock/"soon" state until the screen exists.
3. **Shop / offers / No Ads / Starter** — spec done (T-054), numbers done (T-068), IAP (T-055), UI (T-056).
4. **Win chest** — T-057 + reveal overlay T-058; bar on the menu comes from F1.
5. **Chapter strip / road map** — T-059 plan, T-060 build.
6. **Meta loop (wheel, daily tasks, ranks, player level-up)** — T-069 design -> T-070 UI spec -> T-071..T-074 build.
7. **Season pass, war chest, skill overlay** — not built.

## 3. New task lines for TASKS.md (not duplicates of T-054..T-063, T-066..T-077)

- [ ] T-N1 Prefab pipeline for new screens: each Figma popup/screen is a prefab under `Assets/Game/Prefabs/UI/` created by an editor builder (not hand-edited), shown by a UI service, with a smoke test that instantiates every prefab · @developer-middle · after T-066
  - Що: зараз весь UI будує `ArmorRushBuilder` у сцені; нові екрани мають бути префабами, які підключаються у грі.
  - Де: Assets/Game/Scripts/Editor (новий `PrefabScreenBuilder`), Assets/Game/Scripts/UI (UIView, UIRoot), Assets/Game/Prefabs/UI.
  - Як: перевикористати `UIKit` і Steel-спрайти; префаби створює редакторський білдер (не руками); `UIRoot` відкриває/закриває за ключем; один тест створює всі префаби без помилок.
  - Готово, коли: DailyGiftPopup відкривається як префаб, решта екранів лише додають префаб + білдер-метод.
- [ ] T-N2 Hub navigation: bottom nav (SHOP / GARAGE / BATTLE / ROAD / RANKS) and side button column with badges, from main_menu frame; locked buttons for screens that are not built yet · @developer-middle · after T-N1
  - Що: видимий результат у меню, точка входу для всіх нових екранів.
  - Де: Docs/Screens/v3/main_menu.png; MainMenuScreen, ArmorRushBuilder (BuildMenu).
  - Як: без гемів (D1), без банера; бейдж-лічильник на кнопках через існуючий `Badge`; кнопка без екрана показує "SOON", не веде в порожнечу.
  - Готово, коли: меню виглядає як кадр main_menu (мінус гейми/банер), Garage і Daily працюють з нових кнопок, відео в Recordings.
- [ ] T-N3 Compare the restyled game with Docs/Screens/v3 (menu, daily popup) and fix deviations · @developer-junior · after T-050 merge
  - Що: звірити скріншоти гри з v3, виправити відступи/кольори/шрифти.
  - Готово, коли: список розбіжностей з T-066 закритий.

## 4. Decisions needed
- Order: do T-N1 + T-N2 right after T-066 so the next visible result is the new menu.
- Gems stay hidden (D1) while Figma shows them on 10 frames: keep.
- Deferred: season pass, war chest, skill overlay: confirm.

## 5. Notes
- MCP `figma-desktop` needs Figma Desktop with the MCP server on port 3845; the bridge works without it. T-067 should document the bridge as the primary path.
- Branch: the working copy is on `feature/ATV-32-economy-curve` with many uncommitted changes, so I did not switch to `develop`. Only new untracked files were added (`Docs/Screens/v3/*.png` and this doc).
