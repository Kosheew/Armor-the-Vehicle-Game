# Shop, offers, win chest, chapter strip - UI spec (T-054)

Date: 2026-12-07. Author: designer agent. Status: draft for developers. Docs only, no code and no asset changes.
Sources: Figma exports in `Docs/Screens/v2/` (shop_screen, no_ads_popup, starter_offer_popup, war_chest_popup, chest_reward_overlay, road_map_screen), `Docs/Design/2026-12-07-restyle-spec.md` (style, sprites), `Docs/Design/2026-12-06-figma-feature-map.md` (decisions D1-D6), `Docs/MONETIZATION_PLAN.md`, `Docs/Design/2026-12-06-soft-launch-1-spec.md`.

Not consulted: the studio skills (button visual rules, reward chest opening, safe area and banner layout, particle effects). Access to `SKILLS-CATALOG.md` was refused in this session. The developer or animator must check sections "Motion" and "Layout" against those skills before building and note any difference here.

## 0. Rules and mismatches with Figma

Frame: canvas 1179x2556, ScaleWithScreenSize, Expand. All sizes below are in this frame (1080 values x 1.092). Minimum touch target 105 px. Safe area is handled by the `UI/Safe` root. No banner in soft launch #1, but keep the bottom 160 px free on Shop and Chapter strip so a banner can be added later.

Decisions applied:
- D1 no gems. Every Figma gem counter, gem pack, gem reward tile and "80 gems" line is removed.
- D6 no "-80%" hex and no crossed-out "$14.99". The Starter Pack shows only true value.
- Bombs do not exist in the game. Removed from the Starter Pack and the chest rewards.
- Banner placeholder is not built.
- Stars are not used (Phase D rule). Road map node shows only completed / current / locked / boss.
- Phase D starts only after the gate D1 >= 35%. Nothing here goes into soft launch #1.

Mismatches that need a decision (open points, section 9):
1. Starter Pack contents. Figma: 5000 coins, 80 gems, 2 chests, 24h no ads, 5 bombs. Spec: coins + chests only.
2. Road map bar says "AREA 2 - 11 / 20", the chapter plan is 10 levels per chapter. Spec uses `n / 10` (T-059 confirms).
3. War Chest "BREAK IT $2.99" adds a second coin-for-money path. Spec describes it but marks it later (not in the first build).
4. Coin pack 30 000 is almost a full upgrade path (about 38 000). Needs analyst review.

Style: Steel & Hazard from the restyle spec. Use existing builder helpers (`UIKit`: At, Box, Picture, Sliced, Label, Outline, Button, Fill, Popup, CoinPlate, RoundButton, CloseButton, Badge, Card, Dim, Row). Font Nunito-Black SDF. No new colours.

Reused sprites (25 Steel from `SteelSpriteFactory`): steel_panel, steel_panel_rivets, steel_well, steel_card, steel_plaque, btn_orange, btn_teal, btn_red, btn_green, btn_steel_disabled, btn_octagon, btn_close_hex, bar_track_steel, bar_track_panel, bar_fill_green/yellow/red/orange/teal, hazard_strip, ribbon_orange_hazard, pill_red, toggle_*, dim_vignette. Existing art: coin, coins_pile, you_win, rays, confetti.

Button colour rules: orange = primary (buy, claim, play), teal = rewarded video only, red = close and tags, green = confirm owned/ready, disabled steel = unavailable (label A9B0C8).

## 1. Shared architecture

### 1.1 Services

| Need | Service | Status |
| --- | --- | --- |
| Coins read/spend/add, `Changed` event | `ProgressService` (`Coins`, `TrySpend`, `AddCoins`) | exists |
| Save | `SaveService` / `SaveData` | exists, new keys below |
| Rewarded video for free coins | `IRewardedAds` (`IsReady`, `ShowAsync("free_coins")`) | exists |
| Analytics | `IAnalytics.Track(name, params (key, value)[])` | exists |
| Sound, haptics | `ISoundService`, `IVibrationService` | exists, new ids below |
| Products, localized price, purchase, restore, receipt check, entitlements | `IIapService` | T-055 (new) |
| Starter offer state and end time | `OfferService` | new, small, depends on `IIapService` |
| Win counter, odds table, roll, grant | `ChestService` | T-057 (new) |
| Chapters, area progress, area chest | `ChapterService` | T-059 (new) |
| Remote Config reward and odds tables | existing Remote Config wrapper (keys `chest_*`, `offer_*`, `shop_*`) | extend |

`IIapService` surface the UI needs (names are a proposal for T-055, not code): `IsReady`, `GetPrice(productId)` returning localized string or null while loading, `Purchase(productId)` async result (Success / Cancelled / Failed / Pending), `Restore()` async, `IsOwned(productId)` for non-consumables, event `EntitlementsChanged`. Coins are granted by `IIapService` through `ProgressService.AddCoins` only after the receipt check, then saved before the success UI is shown.

### 1.2 Product ids

`no_ads`, `starter_pack`, `coins_small` ($0.99, 2 000), `coins_medium` ($4.99, 12 000), `coins_large` ($9.99, 30 000). Store ids follow the studio naming in T-055. Prices on screen always come from the store, never hard-coded.

### 1.3 New SaveData keys

`SaveData` is JSON via `JsonUtility`: only fields, arrays and lists, no dictionaries. Increase `version` and clamp defaults. The save-progress-keys skill covers PlayerPrefs keys; here use it only if a flag is stored in PlayerPrefs. Otherwise add the fields to `SaveData` and mention them in the T-055 / T-057 / T-059 PRs.

| Field | Type | Meaning |
| --- | --- | --- |
| `noAdsOwned` | bool | entitlement, survives restore |
| `starterState` | int | 0 NotOffered, 1 Active, 2 Purchased, 3 Expired |
| `starterEndUnix` | long | absolute UTC end time, set once when offer starts |
| `starterShownCount` | int | popup auto-shows (cap) |
| `iapTransactions` | string[] | processed transaction ids (no double grant) |
| `freeCoinsDay` | int | day index of the last free-coin claim (same day counter as daily gift) |
| `freeCoinsToday` | int | claims made that day (cap 5) |
| `chestWins` | int | wins toward the next chest (0..3 or 0..5) |
| `chestReady` | bool | chest waits to be opened |
| `chestOpened` | int | lifetime count, for analytics and pity |
| `chapterRewardBits` | int | bit per claimed area chest |
| `shopSeen` | bool | first-open marker, hides the NEW dot |

Starter offer start rule: Active begins at the end of level 3 win (after the tutorial) or on the first menu return after it, and `starterEndUnix = nowUtc + offer_starter_hours*3600`. If device time goes backward by more than 5 minutes compared with the last saved time, do not extend the offer (keep the old end). On `now >= starterEndUnix` state becomes Expired and the offer is removed, never restarted.

### 1.4 Entry points and wiring

- Menu: add a Shop button in the right column under the daily gift button (round button 150x150, chest/cart icon, `NEW` dot until `shopSeen`). Tapping the coin plate (`+` chip at its right, 105x105 hit) also opens Shop.
- Menu: Starter offer chip (pill 330x105, orange, label timer `HH:MM:SS`) below the Shop button while state Active. Auto-shows the popup once per launch after the daily gift, never before level 4, never when `Busy`.
- Win overlay: chest widget (section 5). Garage: when a purchase is not affordable, secondary link "Get coins" opens Shop (coin plate `+` does the same).
- Road map: reached from the level label on the menu (tap) and shows the current chapter.
- Android Back order in `UIRoot.Back()`: purchase confirmation / reveal (ignored) > chest reveal > Starter > No Ads > Shop > chapter strip > dailyGift > settings > garage. New popups must report `IsShown` and sit before `dailyGift`.
- `UIRoot` gets new `[SerializeField]` fields and `Bind(...)` calls for `ShopScreen`, `NoAdsPopup`, `StarterOfferPopup`, `ChestRewardOverlay`, `ChapterStripScreen`. The builder wires them with `UIKit.Set`, like the existing screens. Opening is blocked while `Busy`.
- During a purchase in progress (Pending) all shop buttons are disabled, Back is ignored, a 105 px spinner shows on the tapped button. Timeout 30 s then error state.

### 1.5 Analytics (names <= 40 chars, snake_case, Firebase rules from the event plan)

| Event | When | Params |
| --- | --- | --- |
| `shop_open` | Shop shown | `source` (menu/coin_plate/garage/win/offer), `level` |
| `shop_product_view` | popup or card first visible per open | `product_id`, `source` |
| `iap_start` | purchase tapped | `product_id`, `source`, `price_micros`, `currency` |
| `iap_success` | receipt ok, goods granted | `product_id`, `source`, `price_micros`, `currency`, `coins_granted` |
| `iap_fail` | cancelled or error | `product_id`, `reason` (cancelled/store/network/receipt/timeout) |
| `iap_restore` | restore tapped, result | `restored` (int count), `result` (ok/none/error) |
| `offer_shown` | starter popup or chip shown | `offer_id`, `seconds_left`, `trigger` (auto/chip/menu) |
| `offer_expired` | state changes to Expired | `offer_id`, `shown_count` |
| `free_coins_claim` | video reward granted | `coins`, `claims_today` (placement `free_coins` also goes through the ad events) |
| `chest_progress` | win counted | `wins`, `needed` |
| `chest_open` | chest opened | `chest_id`, `coins`, `doubled` (0/1), `level` |
| `chapter_open` | strip shown | `chapter`, `level` |
| `chapter_reward_claim` | area chest claimed | `chapter`, `coins` |

Revenue is read from the store/Firebase `in_app_purchase`; do not duplicate it in custom events.

### 1.6 Sound and haptic ids (new, event names)

`ui_shop_open`, `ui_purchase_success`, `ui_purchase_error`, `ui_timer_tick` (last 60 s only, quiet), `chest_shake`, `chest_open`, `chest_reward_pop`, `chest_claim`, `chapter_node_unlock`, `chapter_node_pop`. Reuse `popup_open`, `popup_close`, `coin`, `whoosh`, `denied`. Haptics: `Light` on node/tile taps, `Medium` on purchase success and chest open, `Heavy` on boss node unlock, `Error` on failed purchase. Respect the vibration setting.

### 1.7 Common popup motion

Entrance: dim 05060F 80% fades in 180 ms linear; panel scale 0.88 to 1.0 in 220 ms OutBack(1.4); panel alpha 150 ms. Exit: 140 ms InQuad, scale to 0.94. The current `UIView.Appear` uses 0.8 to 1.0 in 280 ms; use the restyle spec values if that helper is changed, otherwise keep the existing helper and do not fork a new one. Unscaled time only (no DOTween, use coroutines). Button press feedback: scale 0.94 in 80 ms (`ButtonFeedback`).

## 2. Shop screen

Goal: let the player add coins safely (free video, coin packs) and find No Ads and the Starter Pack. Player action: tap a product.

Entry points: menu Shop button, coin plate `+`, Garage "Get coins", Starter chip (scrolls to the offer).

Layout (full screen, inside safe area; background steel_panel over dim_vignette, the 3D scene stays hidden behind):
- Header (y -0..-240): coin plate (existing `CoinPlate`) left, x 60, 420x105. Close red hex (`btn_close_hex`) right, 126x126, top-right with 48 margin. Title "SHOP" centred, gold style, 84 pt. Hazard strip 1179x30 below, y -260.
- Scroll area y -300 to -2300 (vertical, `ScrollRect`, elastic 0.1, no scrollbar), content width 1059, margin 60, vertical spacing 36:
  1. Starter card (only state Active): `steel_card`, 1059x520. Left: art (car + chest) 420x340. Right: title "STARTER PACK", two reward lines (coins amount, chest count), red pill timer `ENDS IN HH:MM:SS`, orange buy button 480x150 with price. Tap card body opens the Starter popup.
  2. No Ads card (hidden or Owned state): `steel_card` 1059x330. Left TV icon 240x240, title, subtitle, orange button 400x140 with price.
  3. Free coins row: `steel_plaque` 1059x210. Coin icon, "FREE +100", counter `3/5 left`, teal WATCH button 330x140 with play icon.
  4. Section header "COINS" 1059x90 (left label, hazard strip underline).
  5. Three coin cards in a row (`steel_card`, 330x480 each, gap 34): top tag (pill_red) on the middle "POPULAR" and the right "BEST VALUE", coin pile art scaled by size (small/medium/large), amount label, orange button 290x120 with price.
  6. Footer: text link "Restore purchases" (iOS only, 105 px high, centred, secondary text 9AA4C8, underline), then terms and privacy links 36 pt. Android hides Restore (but T-055 may keep a hidden hook).
- Bottom 160 px kept free (banner later).

Elements and states:
- Price label: Loading (store not ready): button disabled steel with "..." and a 40 px spinner; Ready: orange with localized price; Unavailable (store error): button disabled, label "Unavailable", whole product card dimmed to 60%, one toast `shop.store_unavailable` at top; Pending: spinner in the button, others disabled; Purchased (No Ads, Starter): card replaced by Owned state (green check badge, label "OWNED", button hidden); Error after a try: toast `shop.purchase_failed`, button returns to Ready.
- Free coins row: Ready (video loaded, count < 5, not on tutorial levels L1-3: row hidden there); Loading (spinner in WATCH); NotReady (steel disabled, `ui.ad.not_ready` toast, same as `RewardedButton`); LimitReached (steel disabled, label "Come back tomorrow"); Error (`ui.ad.failed` toast). Reuse `RewardedButton` logic.
- Not enough coins: not applicable inside Shop (only real-money products and the free video). Garage handles it.
- Empty: no empty state; if the store never loads, show the free coins row and the "Store unavailable" banner (420x90, red pill) at the top of the scroll.

Data: `IIapService` (prices, owned), `OfferService` (starter), `ProgressService` (coin plate, `AddCoins` for free video), `IRewardedAds`. Save: `noAdsOwned`, `starterState`, `starterEndUnix`, `freeCoinsDay`, `freeCoinsToday`, `shopSeen`.

Motion: screen slides up 120 px with fade, 240 ms OutCubic (use `UISlideIn`); cards stagger 40 ms each, up to 6; coin value counts up 400 ms on coin change (reuse existing coin plate refresh); purchase success: coins fly from the card to the plate (8 coin sprites, 500 ms, 25 ms stagger, arc), plate pulse 1.0 to 1.15 in 120 ms (`UIPulse`), sound `ui_purchase_success`, haptic Medium. Timer text updates every second via an unscaled-time coroutine; in the last 60 s the pill pulses 1.0 to 1.06 every 1000 ms.

Analytics: `shop_open`, `shop_product_view`, `iap_*`, `free_coins_claim`.

## 3. No Ads popup

Goal: explain what No Ads removes and sell it once for $4.99. Player action: buy or restore.

Entry points: Shop No Ads card, after the second interstitial (info chip "Remove ads" 105 px high, max once per session), Settings row "Remove ads".

Layout (popup, `UIKit.Popup`, centred, 1000x1480):
- Ribbon (ribbon_orange_hazard) 760x150 on the top edge with title "REMOVE ADS".
- Close red hex 126x126, top-right overlapping the panel by 30.
- Well (`steel_well`) 840x420 with the TV picture (no ad crossed out) 360x300 centred.
- Three benefit rows 840x120 each, 24 gap: green check icon 72x72 + text. Rows: "No pop-up ads", "No banner ads", "Reward videos stay optional".
- Buy button orange 640x160 label price. Under it the text link "Restore purchases" 105 px high (iOS visible, Android hidden).
- Hazard strip 1000x30 at the bottom edge.
- Tap outside the panel closes, same as the close hex.

States: Loading price (button disabled, "..." and spinner); Ready; Pending (spinner, close disabled); Purchased (title "REMOVE ADS" becomes "ADS REMOVED", button green "OWNED" disabled, auto-close after 1200 ms); Error (toast `noads.failed`); Restore: Pending spinner on the link, success toast `noads.restored` and Purchased state, none found toast `noads.nothing_to_restore`. Disabled when already owned: the entry in Shop and Settings is hidden.

Data: `IIapService.Purchase("no_ads")`, `IsOwned`, `Restore`. Save: `noAdsOwned`, `iapTransactions`. On purchase the ad layer must stop interstitials and banners at once (service flag, not a UI check). Rewarded stays available.

Motion: standard popup motion; benefit rows slide in from the left 80 px, 160 ms OutCubic, 60 ms stagger after the panel; purchase success: green button flash 150 ms, check icons pop 1.0 to 1.2 to 1.0 in 240 ms, `ui_purchase_success`, haptic Medium.

Analytics: `shop_product_view` (product `no_ads`, source), `iap_start/success/fail`, `iap_restore`.

## 4. Starter offer popup

Goal: one limited-time starter bundle for the new player. Player action: buy or dismiss.

Entry points: auto-show (once per launch, max 3 times total, only state Active, level >= 4, never during FTUE, never when a run is starting), menu chip, Shop card.

Layout (popup 1000x1560):
- Ribbon "STARTER PACK" 760x150, close hex top-right.
- Picture well 840x440: car art left and chest art right (new art), no discount hex.
- Timer pill (`pill_red`) 560x96 centred below the well: "ENDS IN 23:59:10" (format `HH:MM:SS`, `D HH:MM` when over 24 h). Taken from `starterEndUnix - nowUtc`.
- Contents row: 2 reward tiles 400x300 each: coins (`coins_pile` + "5 000") and chest (closed chest + "x2"). A "Value" line only if the real value is true: "x3 coins vs coin packs", shown only if the content designer confirms the number, otherwise hidden.
- Price: single price label 120 pt (no crossed-out price), orange buy button 700x170.
- Hazard strip bottom.
- A small "No thanks" is not shown; the close hex is the dismissal.

States: Loading price (disabled); Ready; Pending; Purchased (rewards granted with a reveal, popup closes after claim, chip and Shop card removed, `starterState = 2`); Expired while open (timer hits 00:00:00: buy disabled, label "Offer ended", popup closes after 1500 ms, chip removed, `starterState = 3`, `offer_expired`); Expired on entry (popup never opens); Error (toast `starter.failed`, button back to Ready); Offline (store not ready) behaves as Loading and disables buy.

Honest timer rules: the time is absolute and saved, so closing the app does not reset it. No restart, no extension, no fake countdown. The same end time is shown in chip, Shop card and popup.

Data: `OfferService` (state, end time, remaining), `IIapService.Purchase("starter_pack")`, `ProgressService.AddCoins`, `ChestService.GrantChests(2)` (T-057), Remote Config `offer_starter_hours` (default 24), `offer_starter_coins` (5000), `offer_starter_chests` (2). Save: `starterState`, `starterEndUnix`, `starterShownCount`, `iapTransactions`.

Motion: standard popup motion; timer digits tick with a 100 ms alpha flicker only when under 60 s; on purchase success the two reward tiles fly to the coin plate and the chest button (600 ms, 80 ms stagger), sound `ui_purchase_success`, confetti burst (`confetti`, 1200 ms), haptic Medium.

Analytics: `offer_shown`, `offer_expired`, `iap_*`.

## 5. Win chest and reward overlay

Goal: give a small surprise every few wins and show the odds. Player action: open the chest and claim (optionally double with a video). Coins only.

Chest rule: every 3 wins a chest becomes ready (value `chest_wins_needed` in Remote Config; the plan says 3 at launch and 5 later). Chest tier and odds table come from Remote Config `chest_table` (entries: coins amount, weight). The table is shown to the player.

### 5.1 Chest widget on the Win overlay

- Position: under the reward line on `WinOverlay`, centred, 840x240 plaque (`steel_plaque`).
- Contents: chest icon 180x180 on the left, segmented bar 440x48 (`bar_track_steel` + `bar_fill_orange`) with `n/3` text, an info button "i" 105x105 at the right that opens the Odds panel.
- States: Locked (n < 3: bar shows progress, chest greyed 60%, no button); Ready (n = 3: bar full green, chest pulsing 1.0 to 1.08 in 800 ms loop, orange button OPEN 360x130); Opening (button disabled, reveal plays); Claimed (bar resets to 0, win overlay continues).
- The OPEN button replaces "Next level" focus only visually: Next stays available (never block the loop). If the player taps Next with a ready chest, the chest stays ready in the menu (menu chest button, section 1.4 can host it) and `chestReady` stays true.

### 5.2 Odds panel (mandatory)

Small popup 900x900 (`UIKit.Popup`): title "CHEST ODDS", rows 840x96: coin amount left, chance percentage right (e.g. "300 coins - 55%"). Footer: "Rewards are random. Chests are not sold for money in this build." Percentages sum to 100 and are generated from the same table the roll uses, never typed copy. Opened by the "i" button and also by a link under the OPEN button on the reveal overlay ("See odds").

### 5.3 Reveal overlay (`chest_reward_overlay`)

Layout: full-screen dim, `rays` spinning slowly behind the chest (UISpin, 12 s per turn, alpha 0.5). Ribbon "REWARDS!" 760x150 at y -380. Chest on a podium centred at y -1000, 520x520. Under the chest a single reward tile 420x300 (`steel_card`, coin icon, "+450"). One tile only because gems and bombs are out. Buttons at the bottom: teal "CLAIM x2" 700x150 with a play icon (rewarded, placement `chest_double`), orange "CLAIM" 560x130 below it. Bottom 160 px free.

States:
- Locked: not shown (widget only).
- Ready: widget pulse.
- Opening: tap OPEN, chest shakes, lid opens, reward tile pops (timings in Motion). Inputs are blocked until the tile is shown (about 1500 ms).
- Opened: both claim buttons enabled. The reward is already saved at the moment the lid opens (so closing the app never loses it). CLAIM only closes the flow and plays the fly-to-plate animation.
- Double: teal button loading (spinner), success doubles the tile with a count-up and a "x2" stamp, then claim is automatic after 900 ms; NotReady / failed video: the teal button becomes steel disabled with `ui.ad.not_ready`, orange CLAIM stays; teal hidden on levels 1-3 and when rewarded is off.
- Error: if saving fails, show toast and retry silently; never lose the reward.

Data: `ChestService` (`Wins`, `Needed`, `IsReady`, `Open()` returns the rolled reward and saves it, `Odds` list), `ProgressService.AddCoins`, `IRewardedAds` (`chest_double`). Save: `chestWins`, `chestReady`, `chestOpened`.

Motion (all unscaled, 60 fps targets):
- Widget bar fill: 400 ms OutCubic when a win is counted, the new segment pops 1.0 to 1.2 to 1.0 in 220 ms.
- Overlay in: dim 180 ms; chest drops from y +300 with OutBounce 420 ms; rays fade in 300 ms; sound `popup_open`.
- Shake: chest rotates +-6 degrees for 600 ms at 24 Hz decaying, sound `chest_shake`, haptic Light pulses each 120 ms.
- Open: lid rotation 0 to -70 degrees in 220 ms OutBack, flash white 120 ms, sparkle burst (30 particles, 600 ms), sound `chest_open`, haptic Medium.
- Reward pop: tile scale 0 to 1.1 to 1.0 in 380 ms OutBack, number counts up 600 ms, sound `chest_reward_pop`.
- Claim: coin sprites (10) fly to the coin plate 500 ms with 30 ms stagger, sound `coin` for each fifth sprite, `chest_claim` at the end, plate pulse. Total overlay exit 200 ms.
- Reduce motion (if the project later adds the option): skip shake, show the tile in 150 ms.

Analytics: `chest_progress`, `chest_open`, `ad_rewarded_*` with `placement=chest_double`.

### 5.4 War Chest (piggy bank) - later

Not in the first build (feature map recommends waiting for economy proof). Spec for when it is approved:
- Popup 1000x1500. Title "WAR CHEST", subtitle "Win battles to fill the safe!". Safe art on a podium 560x560 in a well.
- Bar 800x72 (`bar_track_steel` + `bar_fill_orange`) with coin icon and text "2 160 / 3 000". Caption "Full safe holds 3 000 coins".
- Orange button "BREAK IT $2.99" 700x160; before 1 500 coins it is disabled with caption "Available from 1 500 coins".
- States: Filling (progress, button disabled below the minimum), Breakable (button active, safe glows), Full (bar green, safe shakes, label "FULL"), Pending/Error as in Shop, Empty (0 coins, hint "Win battles to fill the safe").
- Needs `IIapService` product `war_chest`, save keys `warChestCoins`, and a rule for the share of win coins that go in. Open point: this takes coins away from the player's balance unless it is an extra mint; decide before building.
- Motion: coin drops into the safe 300 ms per win, break animation 800 ms, coins pour to plate.

## 6. Chapter strip (road map)

Goal: show where the player is on the highway and what is next. Player action: see progress and tap PLAY on the current level (or the area chest when ready).

Entry points: tap the level label on the menu, after a win when a chapter is completed, Shop closes back to the menu.

Layout (full screen, inside safe area):
- Header y -0..-240: coin plate left (with `+` opening Shop), close hex right (126x126), title "ZOMBIE HIGHWAY" centre, gold, 72 pt. Hazard strip below.
- Chapter bar y -280: `bar_track_panel` 900x72, fill `bar_fill_teal` (or yellow), text "AREA 2 - 1 / 10" (area number, level in chapter, chapter size; Figma shows "11 / 20", see mismatch 2). Area chest icon 150x150 at the right of the bar: Locked (grey, padlock), Ready (pulsing, tap to claim), Claimed (open, dimmed).
- Map area y -420 to -2100, vertical scroll anchored so the current node is at 55% height on open (scroll animates to it, 500 ms OutCubic). Nodes 7 per screen:
  - Octagon node 210x210 (`btn_octagon`): Completed (green, check), Current (yellow, level number 96 pt, pulse, "YOU" marker with car icon), Locked (steel grey, padlock), Boss (red, skull, bigger 270x270), boss node at levels 5 and 10 of the chapter, with a chest icon on the boss reward.
  - Zig-zag path: nodes alternate x at 35% and 65% of the width, vertical spacing 280 px. Dotted path between nodes, 18 px dots, colour 8E97B8 at 60%; completed segment solid orange.
  - Side art (car and zombie, existing art) 240 px at the edges, behind the nodes, 30% alpha, no interaction.
- Primary button at the bottom: orange "LEVEL 12" 800x170 (`btn_orange`), at y +220 from the bottom. Pressing starts the level (same as Play).
- No banner placeholder, bottom 160 px free.

States: Loading (no chapter data, skeleton nodes greyed, button disabled; should not happen as data is local); Current node; Completed nodes (no stars at first); Locked nodes (tap = shake 160 ms + toast `chapter.locked`, sound `denied`); Boss node (red, shows `Boss` label, FTUE-safe); Area chest locked/ready/claimed; End of the chapter list (last built chapter: final card "More areas soon"); Error (chapter data invalid): fall back to the plain menu, log a warning.

Rewards: area chest pays coins from `chapter_rewards` (Remote Config, per chapter), granted once, bit saved in `chapterRewardBits`. A reveal reuses the chest reward overlay (section 5.3) without the Double button unless `chest_double` is allowed.

Data: `ChapterService` (`CurrentChapter`, `LevelInChapter`, `ChapterSize`, `IsBoss(level)`, `AreaChestState`, `ClaimAreaChest()`), `ProgressService.Level`, `ProgressService.GetDifficulty` (levels %5 Hard, %10 SuperHard match boss nodes at 5 and 10). Save: `chapterRewardBits`.

Motion: screen enters with fade 180 ms and nodes pop in order from the current node outward (50 ms stagger, 200 ms OutBack); current node pulse 1.0 to 1.08 in 900 ms loop; after a win, the finished node turns green with a 240 ms check stamp and the path segment fills in 400 ms toward the next node, then the next node unlocks with `chapter_node_unlock` and haptic Light (Heavy for a boss). Area chest ready: shake 400 ms every 3 s. Sounds `chapter_node_pop`.

Analytics: `chapter_open`, `chapter_reward_claim`.

## 7. Copy and localisation keys

All strings go to the localisation table; English is the source. Keys:

| Key | English |
| --- | --- |
| `shop.title` | SHOP |
| `shop.coins` | COINS |
| `shop.free_title` | FREE +{0} |
| `shop.free_left` | {0}/{1} left |
| `shop.free_limit` | Come back tomorrow |
| `shop.watch` | WATCH |
| `shop.popular` | POPULAR |
| `shop.best_value` | BEST VALUE |
| `shop.owned` | OWNED |
| `shop.price_loading` | ... |
| `shop.unavailable` | Unavailable |
| `shop.store_unavailable` | Store is unavailable. Try again later. |
| `shop.purchase_failed` | Purchase failed. You were not charged. |
| `shop.restore` | Restore purchases |
| `shop.terms` | Terms of use |
| `shop.privacy` | Privacy policy |
| `shop.get_coins` | Get coins |
| `noads.title` | REMOVE ADS |
| `noads.title_done` | ADS REMOVED |
| `noads.row_popup` | No pop-up ads |
| `noads.row_banner` | No banner ads |
| `noads.row_rewarded` | Reward videos stay optional |
| `noads.shop_title` | NO ADS |
| `noads.shop_sub` | Removes banner and pop-up ads. Reward videos stay optional. |
| `noads.failed` | Could not remove ads. Try again. |
| `noads.restored` | Purchases restored |
| `noads.nothing_to_restore` | Nothing to restore |
| `starter.title` | STARTER PACK |
| `starter.ends_in` | ENDS IN {0} |
| `starter.coins` | {0} coins |
| `starter.chests` | x{0} chest |
| `starter.ended` | Offer ended |
| `starter.failed` | Purchase failed. Try again. |
| `starter.value` | x{0} coins vs packs (only if true) |
| `chest.widget_title` | WAR CHEST |
| `chest.progress` | {0}/{1} |
| `chest.open` | OPEN |
| `chest.rewards` | REWARDS! |
| `chest.claim` | CLAIM |
| `chest.claim_x2` | CLAIM x2 |
| `chest.odds_title` | CHEST ODDS |
| `chest.odds_row` | {0} coins - {1}% |
| `chest.odds_note` | Rewards are random. |
| `chest.see_odds` | See odds |
| `warchest.title` | WAR CHEST |
| `warchest.sub` | Win battles to fill the safe! |
| `warchest.break` | BREAK IT |
| `warchest.full_hint` | Full safe holds {0} coins |
| `warchest.min_hint` | Available from {0} coins |
| `chapter.title` | ZOMBIE HIGHWAY |
| `chapter.area` | AREA {0} - {1} / {2} |
| `chapter.level_button` | LEVEL {0} |
| `chapter.boss` | BOSS |
| `chapter.locked` | Win the earlier levels first |
| `chapter.you` | YOU |
| `chapter.soon` | More areas soon |
| `ui.ad.not_ready` | existing |
| `ui.ad.failed` | existing |

Plural and number format: use the existing `UIText.Number` (thousands separator). Prices are never put in keys.

## 8. Assets

Existing, reuse: 25 Steel sprites, coin, coins_pile, confetti, rays, you_win, Art/car, Art/zombie, Nunito-Black SDF.

New for the artist (list only):
1. Shop button icon (cart or chest), 150 px; Starter chip icon.
2. TV no-ads icon 360x300 (also small 240x240).
3. Benefit check icon (green) 72x72 and benefit lock/TV icons if needed.
4. Coin pack art, three sizes (small pile, medium bag, large crate), 260x240 each.
5. Starter picture: car + chest composition 840x440.
6. War chest: closed chest 520x520, open chest (lid separate layer), podium, glow; same art used in the widget at 180x180 (and a greyed variant by tint).
7. Safe (war chest popup, later) 560x560.
8. Info "i" round icon 105x105.
9. Octagon node states: completed check, current "YOU" marker, locked padlock, boss skull (icons on top of `btn_octagon`, tinted by code).
10. Dotted path dot, 18 px, and a solid segment sprite.
11. Area chest icon (closed, ready glow, open).
12. Spinner (can reuse a rotating sprite from loading screen if one exists).
13. Chest sparkle particle sprite (4-point star), 64 px.

Sounds (sound-designer): the ids in 1.6. Effects: chest sparkle burst and coin fly (particle prefabs, pooled).

## 9. Open points for the lead

1. Starter Pack contents and price: coins + 2 chests, with a "value" line only if the numbers are true. Needs economy sign-off.
2. Coin pack sizes (2k / 12k / 30k): 30k almost equals the full upgrade path (about 38k). Analyst to check.
3. Chest tier: wins needed 3 or 5, reward table and odds. Game designer.
4. War Chest: build or skip. Needs an economy decision.
5. Chapter size 10 versus Figma's 20. T-059 decides.
6. Apple restore flow and the Android hidden restore. T-055.
7. Studio skills were not consulted (access denied); animator to review chest motion against `reward-chest-opening` and `particle-effects`.
8. Time source for offers: device clock with a local anti-rollback rule; a server time is out of scope.

## 10. Implementation split

Sizes: S small, M normal, L large. Tasks in the same group can run in parallel.

| Id | Task | Size | Depends on | Notes |
| --- | --- | --- | --- | --- |
| A1 | Art pack: icons, chest, node icons, coin packs (section 8) | art | none | start first, UI uses placeholders from existing sprites |
| A2 | New sounds (section 1.6) | S | none | sound-designer |
| B1 | `IIapService` T-055: products, prices, purchase, restore, receipt check, `noAdsOwned`, `iapTransactions`, ad layer flag | L | none | blocks real purchases, not UI layout |
| B2 | `OfferService` (starter state, end time, rollback guard, chip data) | S | B1 interface only | can start with a stub of `IIapService` |
| B3 | `ChestService` T-057: counter, Remote Config table, roll, grant, save | L | none | exposes `Odds` for UI |
| B4 | `ChapterService` T-059: chapters, area chest state, save bits | M | chapter plan T-NEW-13 | |
| B5 | SaveData fields and version bump (section 1.3) | S | none | do first, shared by B1-B4 |
| C1 | Shop screen + No Ads popup + Starter card/popup + menu Shop button, Starter chip, coin plate `+` (builder + `UIRoot` wiring + Back order) | M | B5, stubbed B1/B2 | one dev, one file set in the builder |
| C2 | Chest widget on Win overlay + odds panel + reveal overlay (without final art) | M | B3 | animator polishes motion afterwards |
| C3 | Chest reveal animation polish (shake, lid, sparkles) | M | C2, A1 | animator |
| C4 | Chapter strip screen + node states + area chest claim | M | B4 | |
| D1 | Analytics events (section 1.5) | S | C1, C2, C4 | analyst reviews names |
| D2 | EditMode tests: offer timer and rollback, chest odds sum and roll bounds, restore idempotence, free coins daily cap | M | B1-B4 | |
| D3 | War Chest popup | M | economy decision | optional, later |

Parallel groups: [A1, A2, B1, B3, B5 first, B4] can run together (B5 lands first); [C1, C2, C4] run in parallel after their service interface exists; C3 after C2 and A1; D1 and D2 last. The builder (`ArmorRushBuilder.cs`) is a shared file: C1, C2, C4 should each add their own `Build*` method and use one merge order (C1, C2, C4) to avoid conflicts. Every new class in its own file, per project rules.

## 11. Acceptance checks

Small phone (16:9 ish, 360x640 dp equivalent):
- Shop scrolls fully, no clipped price, close hex 105 px or larger, all buttons >= 105 px.
- Popups fit with at least 40 px side margin; No Ads and Starter buttons visible without scroll.
- Chest reveal tile and both claim buttons visible; bottom 160 px free.
- Chapter strip: current node and the LEVEL button visible at once.

Tall phone (20:9, notch): nothing under the notch or gesture bar (safe area root), popups stay centred, the map shows at least 7 nodes, header not overlapped by the camera cut-out.

Tablet (4:3): Expand keeps the 1179 frame; popups do not stretch above 1000 px wide; scroll content is centred with side margins; text stays readable; no element is cut off.

Behaviour (all devices):
- Price shows from the store; with airplane mode the buttons are disabled and a toast appears, never a crash.
- Starter timer matches after killing and restarting the app and after changing the device clock back (not extended).
- A purchase cannot be doubled by a double tap; coins are granted once; restart during Pending does not lose goods (transaction ids).
- No Ads removes interstitial and banner at once, rewarded still works.
- Restore button present on iOS, absent on Android, works with no purchases.
- Odds panel percentages sum to 100 and match the roll.
- Chest reward is saved before the claim button is enabled; Back during the reveal does nothing; Next level with a ready chest keeps the chest.
- Free coins stop at 5 per day and reset on a new day; hidden on levels 1-3.
- Android Back follows the order in 1.4; sounds and haptics respect settings.
- No gems, bombs, "-80%", crossed-out price, or banner placeholder on any screen.
- Chapter strip: locked tap does nothing but a shake and toast; boss nodes at 5 and 10 only; the area chest can be claimed once.
