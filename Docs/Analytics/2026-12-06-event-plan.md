# Armor Rush — план подій аналітики і ворота soft launch №1 (2026-12-06)

Задача T-021. Версія гри: 0.3.0 → збірка soft launch №1 (Android, Firebase Analytics + Crashlytics + Remote Config, AppLovin MAX, без IAP).

**Питання:** які події потрібні, щоб за перші 7–10 днів soft launch №1 вирішити «go / iterate / stop», і за якими числами.
**Джерело даних:** немає. Firebase-проєкту ще не існує, у грі лише `LogAnalytics` (консоль). Усе нижче — **план і припущення**, а не результат вимірювань. Діапазон дат: порожній.
**SQL нижче не запускався** (немає датасету). Він написаний за стандартною схемою BigQuery export `events_*` і має бути перевірений у перший день даних.
**Обмеження перевірки:** скіли студії `05-analytics-integration` і `34-firebase-event-parameters` у цій сесії не відкрилися (немає дозволу на читання каталогу). Ліміти Firebase нижче наведені з пам'яті документації Firebase: **звірити зі скілом 34 перед реалізацією**.

## 0. Що є в коді зараз

- `IAnalytics.Track(string name, params (string key, object value)[])` — єдиний метод, без user properties. `LogAnalytics` пише в консоль.
- `GameSession.Track()` шле `level_start`, `level_complete`, `level_fail`, `level_revive`, `level_abandon` з `level`, `attempt`, `time`, `kills`. Це **єдині** події в грі; `GameController` аналітику не викликає.
- `level_fail` летить у момент смерті, **до** рішення про revive. Тому один забіг із revive дає `level_fail` + `level_complete`, і воронка рівнів бреше. План нижче це виправляє (`run_end` рівно один раз за забіг).
- `level_start` / `level_end` — рекомендовані імена Firebase з іншим змістом, тому беремо `run_*`.
- Точки монет: `ProgressService.TrySpend`, `AddCoins`, `TryUpgrade` — єдині входи/виходи монет, події `coins_*` і `upgrade_bought` вішаємо туди. Для `source` / `sink` ці методи треба доповнити параметром причини.
- Реклама: `IRewardedAds.ShowAsync(placement)`, тепер `SimulatedRewardedAds`. Події `ad_rewarded_*` — у MAX-обгортці, `ad_impression` — в `OnAdRevenuePaidEvent`.

## 1. Правила і ліміти Firebase (які дотримано)

| ліміт | значення | як дотримано |
|---|---|---|
| назв подій | до 500 різних | 22 події |
| довжина назви події / параметра | до 40 символів | найдовша `ad_interstitial_skipped` (23) |
| параметрів на подію | до 25 | максимум 14 (`run_end`) |
| значення string-параметра | до 100 символів | списки перків ≤ 40 символів, `perk_id` ≤ 12 символів |
| user properties | до 25; назва до 24, значення до 36 | 7 штук |
| типи | лише string і число (long / double) | bool передавати як `0/1`; обгортка конвертує `int→long`, `float→double` |
| зарезервоване | префікси `firebase_`, `google_`, `ga_`; імена `ad_click`, `ad_query`, `ad_reward`, `ad_exposure`, `session_start`, `first_open`, `screen_view`, `error`… | `ad_reward` **не** використовується (є `ad_rewarded_*`) |
| custom dimensions / metrics у консолі | по 50 | див. розділ 1.2 |

Іменування: `snake_case`, значення — `snake_case` ідентифікатори (`perk_id`, `placement`), без вільного тексту.
**Персональні дані не шлемо:** без імені, пошти, рекламного ID, IP, вільного тексту, `user_id`. Ідентифікатор — лише автоматичний `app_instance_id` Firebase. У користувачів з EEA збір вмикати після consent (UMP); для soft launch №1 країни поза EEA, але обгортку з `SetAnalyticsCollectionEnabled` закласти одразу. Data safety у Google Play має перелічувати Analytics, Crashlytics і рекламу.

### 1.1 Спільні параметри
У таблицях `level` (int) і `attempt` (int, номер спроби цього рівня з `ProgressService.RegisterAttempt`) стоять у кожній події забігу. Тип: `int` → `long`.

### 1.2 Що реєструвати як custom definitions (для консолі; BigQuery має все й так)
Dimensions (string): `placement`, `result`, `perk_id`, `difficulty`, `step_id`, `upgrade_id`, `source`, `sink`, `reason`, `method`, `boss_id`, `killed_by`. Dimensions (число, для зрізів): `level`, `gate_index`.
Metrics: `duration_s`, `kills`, `amount`, `cost`, `value`. Усього ≈ 19 із 50. Реєструвати **до запуску**: дані до реєстрації в консолі не з'являються ретроспективно (у BigQuery вони є завжди).

## 2. Таблиця подій

Формат параметра: `name (type) приклад`.

### 2.1 Забіг

| # | подія | коли летить | параметри |
|---|---|---|---|
| 1 | `run_start` | `GameSession.Play()`, коли таймер пішов | `level` (int) 7; `attempt` (int) 2; `difficulty` (string: `normal`/`hard`/`super_hard`) `hard`; `upgrade_sum` (int, сума рівнів гаража) 9; `coins` (int, баланс) 340; `config_version` (string) `3` |
| 2 | `run_end` | **рівно один раз** на `run_start`: `Won`; або вихід з `OutOfArmor` без revive (retry / меню); або `Abandon()` | `level`; `attempt`; `result` (string: `win`/`fail`/`abandon`) `win`; `difficulty`; `duration_s` (int) 31; `kills` (int) 24; `perks` (string, id обраних через `,`) `multishot,rocket`; `perk_count` (int) 2; `revived` (int 0/1) 1; `armor_left_pct` (int 0–100) 35; `coins_reward` (int) 180; `reward_doubled` (int 0/1) 1; `killed_by` (string: `walker`/`worker`/`punk`/`brute`/`exploder`/`spitter`/`boss`/`none`) `exploder` |
| 3 | `revive_used` | `GameSession.ContinueRun()` | `level`; `attempt`; `method` (string: `rewarded`/`coins`) `rewarded`; `cost` (int, 0 для rewarded) 0; `death_time_s` (int) 22; `killed_by` (string) `brute` |

Замінює `level_start/complete/fail/revive/abandon`. `time` → `duration_s`.

### 2.2 Перки (ворота)

| # | подія | коли летить | параметри |
|---|---|---|---|
| 4 | `perk_offered` | з'явилась трійка воріт (до 3 разів за забіг) | `level`; `attempt`; `gate_index` (int 1–3) 2; `options` (string, 3 id через `,`) `multishot,rocket,fire`; `t_s` (int, секунда забігу) 16 |
| 5 | `perk_picked` | ворота зламано, перк застосовано | `level`; `attempt`; `gate_index`; `perk_id` (string) `rocket`; `options`; `decision_ms` (int, від появи до влучання) 4200; `reroll_count` (int, на цих воротах) 0; `auto_pick` (int 0/1, див. питання 3) 0 |
| 6 | `perk_reroll` | rewarded `reroll_perk` видано, трійка замінена | `level`; `attempt`; `gate_index`; `old_options` (string); `new_options` (string) |

Чесний `perk_id` рахується лише як **обраний**; «показано, але не обрано» береться з `options` мінус `perk_id`. Це дає pick-rate кожного перка без окремої події.

### 2.3 Бос

| # | подія | коли летить | параметри |
|---|---|---|---|
| 7 | `boss_start` | бос з'явився на дорозі (рівні 5, 10, 15…) | `level`; `attempt`; `boss_id` (string) `brute_giant`; `boss_hp` (int) 4200; `perks`; `upgrade_sum` |
| 8 | `boss_end` | бос убитий / машина знищена / вийшов таймер | `level`; `attempt`; `boss_id`; `result` (string: `killed`/`car_lost`/`timeout`) `killed`; `boss_time_s` (int) 24; `boss_hp_left_pct` (int) 0; `armor_left_pct` (int) 41; `revived` (int 0/1) 0 |

### 2.4 FTUE

| # | подія | коли летить | параметри |
|---|---|---|---|
| 9 | `tutorial_step` | один раз на інсталяцію на кожен крок (прапор у save; ключ зареєструвати в Save Progress Editor) | `step_id` (string) `first_kill`; `step_index` (int) 3; `level` (int); `since_open_s` (int, секунд від першого запуску) 48 |

Кроки (порядок і id; `first_gate_*` підігнати під фінальний дизайн FTUE, див. питання 2):

| step_index | step_id | момент |
|---|---|---|
| 1 | `run1_start` | перший `run_start`, рівень 1 |
| 2 | `hint_aim_shown` | показана рука-підказка прицілу |
| 3 | `first_kill` | перше вбивство |
| 4 | `run1_win` | перемога на рівні 1 |
| 5 | `garage_hint_shown` | підказка «відкрий гараж» |
| 6 | `first_upgrade` | перший куплений апгрейд |
| 7 | `run2_start` | рівень 2 розпочато |
| 8 | `first_gate_shown` | перша трійка воріт |
| 9 | `first_perk_picked` | перший обраний перк |
| 10 | `run3_win` | перемога на рівні 3 = кінець FTUE (також `ftue_done=1`) |

### 2.5 Економіка

| # | подія | коли летить | параметри |
|---|---|---|---|
| 10 | `upgrade_bought` | `ProgressService.TryUpgrade` успішний | `upgrade_id` (string: `armor`/`damage`/`fire_rate`/`coin_bonus`) `damage`; `new_level` (int) 4; `cost` (int) 130; `method` (string: `coins`/`rewarded_free`) `coins`; `coins_after` (int) 20; `upgrade_sum` (int) 9; `level` (int, рівень гри) 7 |
| 11 | `coins_earned` | `AddCoins` | `source` (string: `run_win`/`run_partial`/`double_reward`/`daily`) `run_win`; `amount` (int) 180; `balance_after` (int) 520; `level` |
| 12 | `coins_spent` | `TrySpend` | `sink` (string: `upgrade`/`revive`) `upgrade`; `amount` (int) 130; `balance_after` (int) 20; `level` |
| 13 | `daily_claimed` | отримано щоденну нагороду | `day_index` (int 1–7) 3; `amount` (int) 160 |

`coins_earned` летить **один раз за забіг** на джерело (не за вбивство). `rewarded_free` не дає `coins_spent`.

### 2.6 Реклама

`placement` — параметр, а не частина назви події (інакше назв стане 20+ і кожна окремо реєструється). Значення: rewarded `revive`, `double_reward`, `reroll_perk`, `free_upgrade`; interstitial `post_win`, `post_fail`.

| # | подія | коли летить | параметри |
|---|---|---|---|
| 14 | `ad_rewarded_offer` | кнопка rewarded стала видимою (раз на показ екрана / воріт) | `placement` (string) `double_reward`; `level`; `available` (int 0/1, MAX показує готову рекламу) 1; `cap_left` (int, залишок ліміту; -1 без ліміту) 2 |
| 15 | `ad_rewarded_click` | гравець натиснув кнопку | `placement`; `level`; `ready` (int 0/1) 1 |
| 16 | `ad_rewarded_shown` | реклама відкрилась (`OnAdDisplayed`) | `placement`; `level`; `network` (string, `NetworkName`) `applovin` |
| 17 | `ad_rewarded_completed` | нагороду видано (`OnAdReceivedReward`) | `placement`; `level`; `watch_s` (int) 28 |
| 18 | `ad_rewarded_failed` | реклама не показана або не досмотрена | `placement`; `level`; `reason` (string: `not_ready`/`load_failed`/`display_failed`/`dismissed`/`cap`) `dismissed`; `error_code` (int, код MAX, 0 якщо немає) 0 |
| 19 | `ad_interstitial_shown` | interstitial відкрито | `placement`; `level`; `since_last_ad_s` (int) 110; `since_rewarded_s` (int, -1 якщо не було) 75; `runs_since_last` (int) 2 |
| 20 | `ad_interstitial_skipped` | точка показу була, але не показали | `placement`; `level`; `reason` (string: `level_gate`/`cooldown`/`after_rewarded`/`not_ready`/`disabled`) `cooldown`; `since_last_ad_s` (int) 40 |
| 21 | `ad_interstitial_failed` | помилка завантаження чи показу | `placement`; `level`; `reason` (string) `display_failed`; `error_code` (int) 0 |
| 22 | `ad_impression` | MAX `OnAdRevenuePaidEvent` для rewarded **і** interstitial | формат Firebase `ad_impression`: `ad_platform` (string) `AppLovin`; `ad_source` (string, `NetworkName`) `AdMob`; `ad_format` (string, `Format.Label`) `REWARDED`; `ad_unit_name` (string, `AdUnitIdentifier`) `a1b2c3d4e5f6`; `value` (double, `Revenue`, USD) 0.0123; `currency` (string) `USD`. Додатково: `placement` (string); `precision` (string, `RevenuePrecision`) `exact`; `level` |

Правила реклами:
- Interstitial **ніколи** не показується посеред бою і перед revive: точка `post_fail` — лише після відмови від revive. Перевірка: у BigQuery `ad_interstitial_shown` не має йти раніше за `run_end` того ж `attempt`.
- `ad_impression` — єдине джерело доходу від реклами (ARPDAU). Не рахувати дохід за іншими подіями. Це оцінка мережі; перевірити проти звіту MAX через 2–3 дні.
- Банер у плані 4.2 не входить до цієї збірки; якщо додадуть, потрібен `placement=banner_*` без `*_shown` подій, лише `ad_impression`.

### 2.7 User properties (7)

| назва | значення | коли оновлювати |
|---|---|---|
| `max_level` | число як рядок `12` | після `run_end` з `win`, якщо рівень вищий |
| `ftue_done` | `0`/`1` | після кроку 10 |
| `upgrade_total` | число як рядок | після `upgrade_bought` |
| `rewarded_bucket` | `0` / `1_3` / `4_10` / `11p` (за весь час) | після `ad_rewarded_completed` |
| `consent_ads` | `granted` / `denied` / `na` | після consent-діалогу |
| `cfg_ver` | рядок `config_version` з Remote Config | після activate |
| `internal` | `1` для debug / QA / dev-збірок | при старті; **усі звіти фільтрують `internal` ≠ `1`** |

Експерименти Firebase A/B додають свої `firebase_exp_N` автоматично.

### 2.8 Crashlytics (не події)
Custom keys: `level`, `attempt`, `game_state`, `perks`, `cfg_ver`; breadcrumbs (`Log`) на `run_start`, `perk_picked`, `ad_*`. Без персональних даних.

### 2.9 Перевірка перед запуском (QA, DebugView)
1. `count(run_start) = count(run_end)` ±2% (різниця — лише вбиті процеси).
2. У забігу з revive: один `run_end`, один `revive_used`.
3. `perk_offered` ≤ 3 на забіг, `perk_picked` ≤ `perk_offered`.
4. `sum(coins_earned.amount) − sum(coins_spent.amount)` за користувача = баланс `coins` у наступному `run_start`.
5. На кожний `ad_rewarded_completed` є `ad_impression` з тим самим `placement` (±5%, затримка мережі).
6. Жодного `ad_interstitial_shown` на рівнях < `inter_start_level` і жодного всередині забігу.
7. Усі події мають `internal=0` у релізній збірці.

## 3. Воронки і ключові звіти

Джерело: BigQuery `PROJECT.analytics_PROPERTY.events_*` (під'єднати експорт у Firebase **до** запуску: не ретроактивно). Усі запити: Android, одна версія збірки, без `internal`.

Спільний блок (на початку кожного запиту):
```sql
DECLARE d_from, d_to STRING DEFAULT '20261215';   -- діапазон _TABLE_SUFFIX, підставити
DECLARE v STRING DEFAULT '0.4.0';                  -- версія збірки soft launch №1
```

### 3.1 Визначення метрик
- **D1 / D7** = частка користувачів когорти встановлення (дата першого `first_open`), що мають `session_start` рівно на день +1 / +7. Дата — `event_date` у часовому поясі властивості Firebase. D7 читати, коли після останнього дня когорти минуло ≥ 7 повних днів.
- **DAU** = унікальні `user_pseudo_id` із `session_start` за день.
- **Rewarded / Interstitial per DAU** = `count(ad_rewarded_completed)` / `count(ad_interstitial_shown)` за день ÷ DAU.
- **ARPDAU (реклама)** = `sum(ad_impression.value)` за день ÷ DAU, USD.
- **Довжина сесії** = `engagement_time_msec` (з `user_engagement`) на `ga_session_id`; медіана по сесіях.
- **Досяг рівня 5** = частка когорти, що має `run_start` з `level ≥ 5` у день 0.
- **Crash-free users** = звіт Crashlytics для версії збірки (не BigQuery).

### 3.2 FTUE-воронка (унікальні користувачі на кроці)
```sql
SELECT
  (SELECT value.int_value    FROM UNNEST(event_params) WHERE key = 'step_index') AS step_index,
  (SELECT value.string_value FROM UNNEST(event_params) WHERE key = 'step_id')    AS step_id,
  COUNT(DISTINCT user_pseudo_id) AS users
FROM `PROJECT.analytics_PROPERTY.events_*`
WHERE _TABLE_SUFFIX BETWEEN d_from AND d_to
  AND event_name = 'tutorial_step' AND platform = 'ANDROID' AND app_info.version = v
  AND IFNULL((SELECT value.string_value FROM UNNEST(user_properties) WHERE key = 'internal'), '0') != '1'
GROUP BY step_index, step_id ORDER BY step_index;
```
Читати: відсоток від `first_open` і крок-до-кроку. Виток > 15 п.п. на кроці = дефект FTUE (спершу дивитися кроки 2, 5, 6: рука і гараж).

### 3.3 Воронка рівнів 1–20
```sql
WITH e AS (
  SELECT user_pseudo_id, event_name,
    (SELECT value.int_value    FROM UNNEST(event_params) WHERE key = 'level')  AS level,
    (SELECT value.string_value FROM UNNEST(event_params) WHERE key = 'result') AS result
  FROM `PROJECT.analytics_PROPERTY.events_*`
  WHERE _TABLE_SUFFIX BETWEEN d_from AND d_to
    AND event_name IN ('run_start', 'run_end') AND platform = 'ANDROID' AND app_info.version = v
    AND IFNULL((SELECT value.string_value FROM UNNEST(user_properties) WHERE key = 'internal'), '0') != '1')
SELECT level,
  COUNT(DISTINCT IF(event_name = 'run_start', user_pseudo_id, NULL))                        AS starters,
  COUNT(DISTINCT IF(event_name = 'run_end' AND result = 'win', user_pseudo_id, NULL))       AS winners,
  SAFE_DIVIDE(COUNTIF(event_name = 'run_end' AND result = 'win'), COUNTIF(event_name = 'run_end')) AS win_rate_per_run,
  SAFE_DIVIDE(COUNTIF(event_name = 'run_start'),
              COUNT(DISTINCT IF(event_name = 'run_start', user_pseudo_id, NULL)))           AS attempts_per_starter,
  COUNTIF(event_name = 'run_end' AND result = 'abandon')                                    AS abandons
FROM e WHERE level BETWEEN 1 AND 20 GROUP BY level ORDER BY level;
```
Читати: `winners(L) / starters(L)` і `starters(L+1) / winners(L)`. Рівні 5, 10, 15, 20 (бос, hard) мають бути піками `attempts_per_starter`, але win rate на 1-й спробі в межах 50–75%. `abandons` > 10% рівня = гравці тікають посеред забігу.

### 3.4 Реклама на DAU і дохід
```sql
WITH dau AS (
  SELECT event_date, COUNT(DISTINCT user_pseudo_id) AS dau
  FROM `PROJECT.analytics_PROPERTY.events_*`
  WHERE _TABLE_SUFFIX BETWEEN d_from AND d_to AND event_name = 'session_start'
    AND platform = 'ANDROID' AND app_info.version = v
    AND IFNULL((SELECT value.string_value FROM UNNEST(user_properties) WHERE key = 'internal'), '0') != '1'
  GROUP BY event_date),
ads AS (
  SELECT event_date,
    COUNTIF(event_name = 'ad_rewarded_completed')   AS rewarded,
    COUNTIF(event_name = 'ad_interstitial_shown')   AS inter,
    SUM(IF(event_name = 'ad_impression',
           (SELECT COALESCE(value.double_value, value.int_value) FROM UNNEST(event_params) WHERE key = 'value'), 0)) AS revenue_usd
  FROM `PROJECT.analytics_PROPERTY.events_*`
  WHERE _TABLE_SUFFIX BETWEEN d_from AND d_to AND platform = 'ANDROID' AND app_info.version = v
    AND IFNULL((SELECT value.string_value FROM UNNEST(user_properties) WHERE key = 'internal'), '0') != '1'
  GROUP BY event_date)
SELECT event_date, dau,
  rewarded / dau AS rewarded_per_dau, inter / dau AS inter_per_dau, revenue_usd / dau AS arpdau_usd
FROM dau JOIN ads USING (event_date) ORDER BY event_date;
```
Для кожного `placement`: `completed / offer` (охоплення і opt-in) і `completed / click` (дохід до кінця перегляду) — той самий запит із `GROUP BY placement`.

### 3.5 D1 / D7 за когортою встановлення
```sql
WITH installs AS (
  SELECT user_pseudo_id, PARSE_DATE('%Y%m%d', MIN(event_date)) AS d0
  FROM `PROJECT.analytics_PROPERTY.events_*`
  WHERE _TABLE_SUFFIX BETWEEN d_from AND d_to AND event_name = 'first_open'
    AND platform = 'ANDROID' AND app_info.version = v
  GROUP BY user_pseudo_id),
act AS (
  SELECT DISTINCT user_pseudo_id, PARSE_DATE('%Y%m%d', event_date) AS d
  FROM `PROJECT.analytics_PROPERTY.events_*`
  WHERE _TABLE_SUFFIX BETWEEN d_from AND d_to AND event_name = 'session_start')
SELECT i.d0, COUNT(DISTINCT i.user_pseudo_id) AS installs,
  SAFE_DIVIDE(COUNT(DISTINCT IF(a.d = DATE_ADD(i.d0, INTERVAL 1 DAY), i.user_pseudo_id, NULL)), COUNT(DISTINCT i.user_pseudo_id)) AS d1,
  SAFE_DIVIDE(COUNT(DISTINCT IF(a.d = DATE_ADD(i.d0, INTERVAL 7 DAY), i.user_pseudo_id, NULL)), COUNT(DISTINCT i.user_pseudo_id)) AS d7
FROM installs i LEFT JOIN act a USING (user_pseudo_id)
GROUP BY i.d0 ORDER BY i.d0;
```
`d_to` має бути ≥ d0 + 7 днів. Розрізати також за `traffic_source.name` (креатив / кампанія): когорти з різних креативів мають різний D1.

## 4. Ворота soft launch №1

Когорта: Android, 1–2 країни поза EEA, одна версія збірки, без `internal`. Усі пороги D1 / D7 / rewarded взято з `MONETIZATION_PLAN.md` (розділи 6–7) і ваших вказівок, інші числа — **мої пропозиції**, їх треба підтвердити.

**Мінімальна вибірка рішення:** 1 000 інсталів у когорті. При D1 ≈ 35% довірчий інтервал 95% ≈ ±3 п.п. (n = 1 000); ±4,2 п.п. (n = 500). Результат у межах ±3 п.п. від порога (32–38% для 35%; 25–31% для 28%) **не є рішенням**: докупити ≥ 500 інсталів або підтвердити на другій когорті. Проміжний D1-замір — після 500 інсталів, рішення — після 1 000.

| метрика | go | iterate | stop / змінити | що це значить для гри |
|---|---|---|---|---|
| **D1** | ≥ 35% | 28–35% | **< 28%: змінювати ядро** | Головний показник. `< 28%` — ядро (перки, бос, FTUE) не тримає; не будувати мету/IAP. Спершу виключити технічну причину (воронка 3.2, краші, fill реклами) |
| **D7** | ≥ 8% | 4–8% | < 4% (медіана ринку) | У цій збірці мети немає (лише гараж і daily), тому D7 ≥ 10% з плану (етап 4) тут не вимагаємо. Низький D7 при добрій D1 = немає причини повертатися → етап «Мета + IAP» |
| **Crash-free users** | ≥ 99,5% | 98,5–99,5% | < 98,5%: **зупинити закупівлю трафіку**, виправити | Етап 2 плану. Також дивитися ANR і Android vitals (пороги Play: перевірити актуальні) |
| **Rewarded на DAU** | ≥ 2,0 | 1,0–2,0 | < 1,0: перевірити видимість кнопок і fill | ≥ 4 з плану — ціль етапу 4 (з колесом, daily_x2, free_coins). У цій збірці лише 4 розміщення, тому ціль нижча. Окремо: `completed/offer` по кожному placement ≥ 25% |
| **Interstitial на DAU** | 2–6 | 1–2 або 6–8 | < 1 (пейсинг занадто суворий) або > 8 (ризик для D1) | Більше 8 на DAU при забігу 30–60 с = реклама після кожного забігу, піднімати `inter_cooldown_s` |
| **Довжина сесії** (медіана) | ≥ 3 хв і ≥ 3 сесії на DAU | 2–3 хв | < 2 хв | Забіг ~30 с: менше 2 хв = гравець не запускає другий забіг. Додатково: частка `run_end`, після якої є `run_start` ≤ 30 с, ≥ 70% |
| **Досяг рівня 5** (день 0) | ≥ 60% | 40–60% | < 40% | Рівень 5 = перший бос і перший interstitial. < 40% = FTUE або ядро відсікає до першого босу; interstitial майже не працюватиме |
| **FTUE завершили** (крок 10 / `first_open`) | ≥ 70% | 50–70% | < 50% | Пряма причина D1; шукати крок із найбільшим витоком |
| **Win rate боса 1-ї спроби** (рівень 5) | 50–75% | 35–50% або 75–90% | < 35% або > 90% | Занадто просто — немає причини в revive; занадто важко — стіна до першої реклами |
| **ARPDAU (реклама)** | ≥ $0,10 | $0,05–0,10 | < $0,05 | Сценарії low / base з бізнес-огляду. При < $0,05 і D1 ≥ 35% проблема в рекламі (fill, eCPM, placement), не в ядрі |

Правило рішення (в порядку пріоритету):
1. **Crash-free < 98,5%** → зупинити трафік, виправити, перезапустити когорту. Інші метрики не рахуються.
2. **D1 < 28%** (n ≥ 1 000, не в зоні ±3 п.п.) → **змінювати ядро**. План допускає 2–3 ітерації до висновку; якщо воронка 3.2 показує один зламаний крок, це iterate, а не зміна ядра.
3. **D1 28–35%** → iterate: FTUE, перша хвилина, перки; другий замір на новій збірці.
4. **D1 ≥ 35% і crash-free ≥ 99,5%** → **go** до етапу «Мета + IAP», якщо з решти (D7, rewarded, interstitial, рівень 5, ARPDAU) виконано щонайменше 3 з 5. Інакше go з умовою виправити невиконані.

## 5. Remote Config: ключі, якими володіє аналітик / LiveOps

Усі значення мають **вшиті дефолти в застосунку** (гра працює офлайн і до першого fetch). `minimumFetchInterval` 12 год у релізі, 0 лише в debug-збірках. Нові значення активувати **на наступному запуску**, щоб не міняти правила посеред сесії.

| ключ | тип | default | значення |
|---|---|---|---|
| `ads_enabled` | bool | `true` | глобальний вимикач реклами (аварійний) |
| `inter_enabled` | bool | `true` | interstitial загалом |
| `inter_start_level` | number (int) | `5` | перший рівень, з якого показується interstitial |
| `inter_cooldown_s` | number (int) | `90` | мінімальна пауза між interstitial (A/B-ключ №1) |
| `inter_after_rewarded_cooldown_s` | number (int) | `60` | пауза після rewarded |
| `inter_max_per_day` | number (int) | `10` | запобіжник на гравця (моя пропозиція; перевірити за даними) |
| `inter_on_win` | bool | `true` | точка `post_win` |
| `inter_on_fail` | bool | `true` | точка `post_fail` (після відмови від revive) |
| `rewarded_free_upgrade_per_day` | number (int) | `3` | ліміт `free_upgrade` на добу |
| `rewarded_revive_per_run` | number (int) | `1` | ліміт `revive` на забіг |
| `rewarded_double_reward_per_run` | number (int) | `1` | ліміт `double_reward` на забіг |
| `rewarded_reroll_per_run` | number (int) | `1` | ліміт `reroll_perk` на забіг |
| `config_version` | string | `"1"` | мітка набору значень; пишеться в `run_start` і `cfg_ver` |

Правила: ключі `snake_case`; ліміти на добу рахуються за локальною датою пристрою і зберігаються в save.
**Не мої ключі** (власник game-designer, `Docs/Design/2026-12-06-core-review.md`, розділ 3): економіка (`costGrowth`, `baseCost`, `coinsPerKill`, `winReward`, `dailyRewards`…), `firstWinBonus`, `adDoubleMultiplier`, довжина забігу, FTUE-рівні. Аналітик лише підтверджує, що кожна зміна економіки збільшує `config_version`.

## 6. Який A/B-тест запускати першим

**Гіпотеза:** пауза між interstitial 60 с (замість 90 с) дає більше ads-доходу на гравця без втрати D1.
**Ключ:** `inter_cooldown_s`: контроль `90`, варіант `60` (решта ключів однакова).
**Чому саме цей:** при забігу 30–60 с і паузі в меню різниця 90 → 60 с — це різниця між «після кожного 2–3 забігу» і «майже після кожного»; ефект великий і одразу вимірюваний. `inter_start_level` зачіпає лише тих, хто дійшов до рівня 5, економіка (`costGrowth`) проявляється на 3–5 день.
**Primary metric:** ad revenue на інсталяцію за дні 0–3 (сума `ad_impression.value`).
**Guardrails:** D1 (варіант не гірший за контроль більш ніж на 3 п.п.), `rewarded_per_dau` (канібалізація rewarded), медіана довжини сесії, crash-free users. Рішення «варіант виграв» лише коли primary зріс і жоден guardrail не порушений.
**Activation event:** `ad_interstitial_shown` (рахуються лише гравці, що дійшли до реклами; їхній перший показ однаковий в обох гілках, бо пауза ще не діяла).
**Розподіл:** 50/50, лише Android, нова збірка (не змішувати з когортою №1).

**Мінімальна вибірка** (α = 0,05, потужність 80%; розрахунок за формулою двох часток / двох середніх):

| що перевіряємо | припущення | потрібно на гілку |
|---|---|---|
| guardrail D1: не гірше за −3 п.п. (односторонній тест, базовий D1 ≈ 35%) | дисперсія p(1−p) ≈ 0,234 | ≈ 3 200 |
| primary: +15% до ad revenue на користувача за D0–D3 | коефіцієнт варіації ≈ 2,5 (**припущення**, перерахувати за стандартним відхиленням з когорти №1) | ≈ 4 400 |
| для довідки: різниця D1 ±5 п.п. (двосторонній) | | ≈ 1 470 |
| для довідки: різниця D1 ±7 п.п. | | ≈ 750 |

**Мінімум: ≈ 4 500 інсталів на гілку (≈ 9 000 разом)**, потім +3 дні на вікно primary; загалом не коротше 14 днів. Результат читати **лише після** досягнення вибірки і закінчення вікна; проміжні «підглядання» не використовувати для рішення.
**Висновок про терміни:** когорта soft launch №1 (≈ 1 000–2 000 інсталів) для цього тесту замала. У №1 тестів немає — збирається базова лінія (в тому числі σ доходу на користувача для точнішого розрахунку). Тест стартує на soft launch №2 або при розширенні №1 до ≈ 9 000 інсталів. Якщо раніше потрібен тест на ≈ 1 500 інсталів на гілку, він здатен зловити лише різницю D1 ≥ 5 п.п. — підходить лише для великих змін (наприклад, FTUE).
Наступні тести за чергою: `inter_start_level` 5 vs 7; `costGrowth` 1,15 / 1,18 / 1,22 (primary — досягнення рівня 15 до дня 3); 30 с vs 45 с забігу.

## 7. Відкриті питання до людини

1. Чи затверджуєте пороги, які я додав сам (D7 ≥ 8% для №1, rewarded ≥ 2 на DAU, interstitial 2–6, сесія ≥ 3 хв, рівень 5 ≥ 60%, ARPDAU)? У плані є лише D1, D7 ≥ 10% (етап 4) і ≥ 4 rewarded (етап 4).
2. Де в FTUE вперше з'являються ворота-перки (рівень 1, 2 чи 3)? Від цього залежить порядок кроків 8–9 у `tutorial_step`. Також фінальні `perk_id` (6 перків) і `boss_id`.
3. Що відбувається, якщо гравець не зламав жодних воріт до таймера: перк обирається автоматично (тоді `auto_pick=1`) чи нічого? Те саме для `perk_offered` без `perk_picked`.
4. Чи залишити власні `coins_earned` / `coins_spent` (як у завданні) чи використати стандартні Firebase `earn_virtual_currency` / `spend_virtual_currency` (автоматичні звіти)? Можна слати обидві.
5. Чи потрібно дублювати дохід `ad_impression` в AppsFlyer (SDK у студії є, але в задачі не згаданий)?
6. Рекомендована тривалість і країни soft launch №1 і планований обсяг інсталів/день (щоб прикинути, чи реально дійти до 1 000 інсталів і до 9 000 для тесту).
7. Чи «Hard (×5)» і «SuperHard (×10)» з `MetaConfig` лишаються в збірці й збігаються з `difficulty=hard/super_hard` у `run_start`?

## 8. Задачі для TASKS.md (я файл не змінював)

- [ ] Analytics: додати `SetUserProperty` в `IAnalytics`, зробити Firebase-обгортку (bool → 0/1, `int → long`, string ≤ 100, виклики на головному потоці, `LogAnalytics` лишити для редактора) — raccoons-unity:developer-middle
- [ ] Analytics: замінити `level_*` на `run_start`/`run_end`/`revive_used` у `GameSession`, `run_end` рівно один раз, `killed_by` і `perks`
- [ ] Analytics: `perk_offered`/`perk_picked`/`perk_reroll`, `boss_start`/`boss_end`, `tutorial_step` (прапори в Save Progress Editor), `upgrade_bought`, `coins_earned`/`coins_spent` у `ProgressService`, `daily_claimed`
- [ ] Ads: у MAX-обгортці події `ad_rewarded_*`, `ad_interstitial_*` і `ad_impression` (`OnAdRevenuePaidEvent`, формат Firebase)
- [ ] Remote Config: обгортка з вшитими дефолтами, ключі з розділу 5, активація на наступному запуску, `config_version`
- [ ] Firebase (людина): створити проєкт, під'єднати BigQuery export **до** запуску, зареєструвати custom definitions (розділ 1.2), додати `internal`-фільтр у звіти
- [ ] QA: пройти чек-лист 2.9 у DebugView до публікації
- [ ] Analytics: перевірити SQL з розділу 3 на перший день даних і перерахувати σ доходу на користувача для A/B
