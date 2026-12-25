# Shop, Starter Pack, chest: economy decisions (T-068)

Date: 2026-12-07. Author: game designer. Closes points 1-4 of section 9 in `2026-12-07-shop-offers-chest-spec.md`. Coins only, no gems. Docs only.

## 0. Baseline numbers

Source: T-018 target numbers in `2026-12-06-soft-launch-1-spec.md` (section around line 205) and `2026-12-06-core-review.md`: coinsPerKill 3, winReward 80 + 10 per level, boss x1.5 on the win part, upgrade cost base 40/50/70/100 with growth 1.18, max level 20, full upgrade about 38 000.

**Warning for the developer:** `MetaConfig.cs` and `Resources/Configs/MetaConfig.asset` still hold the OLD values (coinsPerKill 2, winReward 70 + 12, growth 1.42, bases 50/60/80/120). With them the full path is about 820 000, not 38 000. Everything below assumes the T-018 values. If they are not applied before Phase D, all sums here are wrong. Check this first.

| Level | Coins per win (about 25 kills) | Source |
| --- | --- | --- |
| 1 | 140 | 75 + 80 - 15 rounding, T-018 |
| 5 (boss) | 255 | T-018 |
| 10 (boss) | 345 | T-018 |
| 15 | about 300 | 75 + 80 + 140 (assumption, same formula) |
| 20 (boss) | about 495 | assumption, same formula |

Planning figure: about 250 coins per win in levels 1-20, about 300 in levels 10-30. Full path 38 000 = about 130 wins. A win is the unit used below. All "per level" values are assumptions until soft launch data exists.

## 1. Starter Pack

| Item | Decision | Why |
| --- | --- | --- |
| Contents | 6 000 coins + 2 chests (chests are ready to open, same table as win chest) | coins + chests only, per D1 and spec; no ads-free time, no bombs, no gems |
| Price tier | USD 2.99 (Tier 3) | matches MONETIZATION_PLAN; the cheapest tier that beats every coin pack per dollar |
| Appears | Active after the win of level 3, popup auto-show from level 4 (spec 1.3) | after the tutorial, before the first upgrade wall (L25-35) |
| Timer | 48 h absolute (`offer_starter_hours` = 48, spec default was 24) | 24 h from L3 ends before many D1 returns; 48 h covers D1 and D2; A/B 24 vs 48 |
| Value line | "25% more coins per $ than the Medium pack" | true, see check below; chest EV is not counted, so the claim is conservative |

Value check: Starter 6 000 / 2.99 = 2 007 coins per $. Medium pack 8 000 / 4.99 = 1 603 per $. Ratio 1.25. With 2 chests (EV 255 each, section 3) the Starter holds 6 510 coins = 2 177 per $ = 1.36x. If the pack sizes or the chest table change, the line must be recomputed or hidden (spec rule).

Size check: 6 000 = 16% of the full path = about 24 wins of income. A one-time purchase, cannot skip the game.

Remote Config: `offer_starter_coins` 6000, `offer_starter_chests` 2, `offer_starter_hours` 48. Chest storage needs a counter, not only `chestReady` (bool): the developer adds `chestsPending` (int) or grants the coins of two rolls at purchase. `ChestService.GrantChests(2)` is in the spec; confirm it stacks.

## 2. Coin packs

| Product | Price | Coins | Coins per $ | vs Small | Share of 38k path | Wins of income |
| --- | --- | --- | --- | --- | --- | --- |
| `coins_small` | $0.99 | 1 200 | 1 212 | 1.00x | 3% | about 5 |
| `coins_medium` | $4.99 | 8 000 | 1 603 | 1.32x | 21% | about 32 |
| `coins_large` | $9.99 | 18 000 | 1 802 | 1.49x | 47% | about 72 |

Decision: the old 2k / 12k / 30k is rejected. 30k is 79% of the path for $9.99 and 12k is a third of it. New sizes: the biggest pack is under half the path, so even the top spender needs two large packs ($20) to reach full upgrades, and soft launch can still read demand. Starter (2 007 per $) stays the best deal on the list, which keeps it honest. Medium is tagged POPULAR, Large BEST VALUE (true by coins per $). Re-check after soft launch: if less than 1% of payers buy Large, move it to 15 000.

IDs stay: `coins_small`, `coins_medium`, `coins_large`. Remote Config `shop_coin_amounts` = `[1200,8000,18000]` (the price still comes from the store).

## 3. Win chest

Wins needed: **3** at launch (`chest_wins_needed` = 3). It lands inside the first session (a player does 3-4 levels), which is the hook. Raise to 5 by Remote Config if chest coins exceed the target below. No pity in the first build.

Reward table, coins only (fixed amounts, not level-scaled; the odds panel shows the same table):

| Reward (coins) | Chance |
| --- | --- |
| 100 | 35% |
| 200 | 30% |
| 300 | 20% |
| 500 | 10% |
| 1 000 | 5% |
| Total | 100% |

Expected value per chest: 0.35*100 + 0.30*200 + 0.20*300 + 0.10*500 + 0.05*1000 = 35 + 60 + 60 + 50 + 50 = **255 coins**.

Versus income: 3 wins pay about 600 coins at levels 5-10 and about 800 at levels 15-20, so a chest adds about 42% early and about 32% later (+25 to 30% if set to 5 wins: 255 / about 1 250). Per win that is about 85 coins, a third of one win. With the rewarded double (assume 50% take rate, assumption) the chest averages about 380, so +48% early. This speeds the 38k path by about 25% on average; accepted, because the wall at L25-35 is the intended pain point and the chest is the soft answer to it. If D7 shows the path finishing before D10, set `chest_wins_needed` to 5.

Free perk reroll as a reward: **not used.** The reroll exists only as a per-run counter (`PerkConstants.RerollsPerRun`, `PerkService.RerollsLeft`, reset each run) and is paid by a rewarded ad, so there is no saved inventory item to give. Adding one is a new feature. Coins only.

Rewarded double rule:
- Button "CLAIM x2" (placement `chest_double`) on the reveal overlay, once per chest, doubles the rolled coins only.
- Hidden on levels 1-3 and when rewarded is off or not ready (spec 5.3).
- The base reward is saved when the lid opens; the double adds the second half only after the ad reports a reward. A failed ad changes nothing.
- No double on the Starter chests? Allowed, same rules (they are normal chests). No double on a purchase.

Remote Config:
- `chest_wins_needed` (int), default `3`.
- `chest_table` (JSON string), default:

```json
{"double_from_level":4,"rewards":[{"coins":100,"weight":35},{"coins":200,"weight":30},{"coins":300,"weight":20},{"coins":500,"weight":10},{"coins":1000,"weight":5}]}
```

The odds panel percentages are computed as weight / sum of weights from this same JSON (spec 5.2). If the sum is 0 or JSON is invalid, use the default above.

## 4. War Chest (piggy bank): skip for now

Do not build it in Phase D. It is a second path to buy coins that competes with the packs and the Starter, and it needs a rule to take part of the win coins away from the player's balance (or an extra mint), which changes the 38k curve before we have any retention or payer data. Reconsider after soft launch, only if D7 payers buy packs repeatedly and coins are the bottleneck; then test as an A/B. Task D3 in the spec stays optional and unscheduled.

## 5. No Ads

$4.99 (Tier 5), non-consumable, as in the spec and MONETIZATION_PLAN. It removes interstitials and banner only; rewarded stays. Reason: the Starter at $2.99 is the first buy, No Ads is the second, and pricing it above the Starter keeps the order clear. A/B idea after soft launch: $3.99 vs $4.99, metric = purchase rate per 100 users who saw the interstitial.

## 6. A/B tests and metrics

| Test | A | B | Metric |
| --- | --- | --- | --- |
| Starter timer | 24 h | 48 h | starter conversion, shown to buy |
| Chest wins | 3 | 5 | levels per session, D1 and D7, coins held at D7 |
| No Ads price | $4.99 | $3.99 | purchase rate, ARPDAU |

Guard metric for all: share of players who finish the full upgrade path before D14 (target below 10%, assumption).

## 7. Tasks (for TASKS.md)

- T-NEW-A: Apply the T-018 numbers to `MetaConfig` and `ConfigBuilder` (coinsPerKill 3, winReward 80 + 10, growth 1.18, bases 40/50/70/100). Without it the economy here does not hold.
  - skill: raccoons-unity:developer-middle
- T-NEW-B: Put these values into the T-055 / T-057 defaults: product amounts (section 2), `offer_starter_*` (section 1), `chest_wins_needed` and `chest_table` (section 3). Starter chests must stack (counter, not bool).
- T-NEW-C: The analyst reviews A/B tests in section 6 and the guard metric after the first week of soft launch.
