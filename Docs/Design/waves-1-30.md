# Хвилі рівнів 1-30 (T-023, частина 1)

Дані для `LevelWaves` / `WaveConfig` / `GateWindow`. Джерела: `2026-12-06-soft-launch-1-spec.md` п.6, `2026-12-06-ui-spec-soft-launch-1.md`, код `Assets/Game/Scripts/Gameplay/Settings/*`, `EnemySpawner`, `ProgressService.BuildModifiers`. Усе, що позначено **(A)**, - припущення до плейтесту і Firebase.

Рішення людини (не обговорюються): вікна воріт на 4 / 9 / 14 с; боси на L5,10,15,20,25,30, спавн боса на 20 с; L1 без воріт, L2 одне вікно з 2 воротами, L3 два вікна, L4+ три; stagger боса 8% (L5 розрахований на куплені апгрейди); пар немає на L1-3; адди L5 без Exploder/Spitter.

## 0. Як читати і вводити

- Одна таблиця = один asset `LevelWaves_Lxx` (`Level` = перший рівень, який його використовує). Рівень без свого asset бере найближчий нижчий (`WaveCatalog.Get`), тому всього **21 asset + 1 страховий (L31)**: 1,2,3,4,5,6,7,8,10,11,12,15,16,17,20,21,22,25,26,27,30,31. Колонка "Рівні" показує, кого він покриває.
- Колонки таблиць - це поля `WaveConfig` у порядку інспектора: `startTime, duration, kind, count, interval, paceStart, paceEnd, minDistance, maxDistance, distanceStep, lane, spread, pairChance, pairFromProgress`.
- `kind`: 0 Walker, 1 Worker, 2 Punk, 3 Brute, 4 Exploder, 5 Spitter. **Скрізь явний kind (не -1)**: вага/`fromLevel` у `EnemySettings` тут не працюють, склад задано самими потоками, тому зміна `fromLevel` (spec п.4.1) для хвиль не потрібна. Ліміти `maxAlive` Exploder/Spitter діють у `Enemy.ChangeKind` (понад ліміт стає Walker).
- `interval` = 0 - вибух (burst): `count` ворогів одразу, кожен наступний на `distanceStep` далі. `interval` > 0 - потік; реальний інтервал = `interval * RunModifiers.SpawnInterval * lerp(paceStart, paceEnd, progress)`. `SpawnInterval` = max(0.6, 1 - 0.025 * step), де step = L-1 (+2 на Hard L5/15/25, +4 на SuperHard L10/20/30).
- `duration` 0 у потоці = до кінця забігу; рахується від `startTime`.
- `lane`/`spread`: 0 / 1 = вся дорога, якщо не вказано інше. Усі потоки: `minDistance` 92, `maxDistance` 112, `distanceStep` 0.
- Пари: тільки Walker/Worker/Punk (Brute/Exploder/Spitter не парувати - `pairChance` 0). `pairFromProgress` 0.5 скрізь.
- Бос-рівні: `hasBoss` = true, `bossTime` = 20. Фаза A = потоки 0-20 с на щільності x0.7 (`interval` поділено на 0.7), фаза B = потоки з 20 с без кінця на щільності x0.5 (`interval` поділено на 0.5). На бос-рівнях `paceStart = paceEnd = 1` і `pairChance = 0`, бо таймер там не веде `progress` (див. п.4, ризик 3).
- Відпочинкові рівні (L6, 11, 16, 21, 26): склад попереднього діапазону, щільність x0.9 (`interval` поділено на 0.9).

## 1. Крива складності 1-30

Пилка: кожен бос (пік) - далі відпочинковий рівень, далі два-три рівні з наростанням, далі знову бос. Win rate - ціль зі spec п.6 (A), fail = 100% - win.

| Смуга | Рівні | Зміст | Ціль win | Ціль fail |
|---|---|---|---|---|
| Онбординг | L1 | FTUE, 12 ворогів, лише Walker, воріт нема | 98-100% | 0-2% |
| Онбординг | L2 | Walker+Worker, 1 вікно (2 ворота, 9 с), 16 | 98-100% | 0-2% |
| Онбординг | L3 | +Punk, 2 вікна, 15-16 (unlosable, ~100% за конструкцією) | 97-100% | 0-3% |
| Розгін | L4 | 3 вікна, вихід Brute, ~21 | 88-92% | 8-12% |
| Бос 1 | L5 | бос 1850 HP, адди без Exploder/Spitter, перевірка куплених апгрейдів | 65-70% | 30-35% |
| Відпочинок | L6 | щільність x0.9; Exploder входить (maxAlive 1) | 88-92% | 8-12% |
| Розгін | L7 | Exploder, 3 вороги під ворота | 82-88% | 12-18% |
| Розгін | L8-9 | Spitter входить на L8 (maxAlive 1) | 80-86% | 14-20% |
| Бос 2 | L10 | бос 2421 HP, адди з 1 Exploder + 1 Spitter | 60-68% | 32-40% |
| Відпочинок | L11 | щільність x0.9, склад L8-10 | 82-88% | 12-18% |
| Середина | L12-14 | новий склад (Exploder 3, Spitter 2 з L12), пари 20% | 72-80% | 20-28% |
| Бос 3 | L15 | бос 2666 HP | 58-65% | 35-42% |
| Відпочинок | L16 | x0.9, склад L11-15 | 78-85% | 15-22% |
| Плато щільності | L17-19 | щільність на плато (SpawnInterval 0.6) | 68-76% | 24-32% |
| Бос 4 | L20 | бос 3237 HP, SuperHard | 55-62% | 38-45% |
| Відпочинок | L21 | x0.9, склад L16-20 | 76-82% | 18-24% |
| Пізня гра | L22-24 | повний склад: до 3 Exploder + 2 Spitter | 65-72% | 28-35% |
| Бос 5 | L25 | бос 3482 HP | 55-62% | 38-45% |
| Відпочинок | L26 | x0.9 | 75-80% | 20-25% |
| Пізня гра | L27-29 | як L22-24 | 65-70% | 30-35% |
| Бос 6 | L30 | бос 4053 HP, SuperHard | 55-60% | 40-45% |

Правила пилки: після кожного боса fail-ціль падає на 20-25 п.п.; між босами ціль піднімається приблизно на 3-6 п.п. за рівень; жоден відпочинковий рівень не вводить новий вид, крім L6 (Exploder, див. п.4 ризик 6).
Очікувані вбивства (A, модель п.3): L1 12, L2 16, L3 ~16, L4 ~21, L5 10 + адди бою, L6-9 21-23, L10 13 + адди, L12-14 26-27, L17-19 28, L22+ 30 (при цьому ліміт `maxEnemies` не перевищується).

## 2. Дані по рівнях

### L1 - asset `LevelWaves_L01` (рівні 1)

`Level` = 1; `hasBoss` = false; `bossTime` = 0; `gates[]` = нема. Види: Walker.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 3 | 0 | 1 | 1 | 60 | 64 | 12 | 0 | 0.5 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 9 | 3.3 | 1.2 | 0.85 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L2 - asset `LevelWaves_L02` (рівні 2)

`Level` = 2; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 9}. Види: Walker, Worker.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 3 | 0 | 1 | 1 | 60 | 64 | 12 | 0 | 0.6 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 3.35 | 1.2 | 0.85 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 5.55 | 1.2 | 0.85 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L3 - asset `LevelWaves_L03` (рівні 3)

`Level` = 3; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}. Види: Walker, Worker, Punk.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 4 | 0 | 1 | 1 | 62 | 66 | 12 | 0 | 0.8 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 4.2 | 1.2 | 0.85 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 7 | 1.2 | 0.85 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 8.4 | 1.2 | 0.85 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L4 - asset `LevelWaves_L04` (рівні 4)

`Level` = 4; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 3.95 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 6.55 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 7.85 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 11 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L5 - asset `LevelWaves_L05` (рівні 5)

`Level` = 5; `hasBoss` = true; `bossTime` = 20; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute. бос, фаза A x0.7 / фаза B x0.5.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 4 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 20 | 0 (Walker) | 0 | 5.6 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 3 | 20 | 0 | 0 (Walker) | 0 | 7.85 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 4 | 0 | 20 | 1 (Worker) | 0 | 9.35 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 5 | 20 | 0 | 1 (Worker) | 0 | 13.1 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 20 | 2 (Punk) | 0 | 11.25 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 20 | 0 | 2 (Punk) | 0 | 15.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 8 | 0 | 20 | 3 (Brute) | 0 | 15.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 9 | 20 | 0 | 3 (Brute) | 0 | 22 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L6 - asset `LevelWaves_L06` (рівні 6)

`Level` = 6; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder. відпочинковий, x0.9.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 4.85 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 8.05 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 9.65 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 12.2 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 11.1 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L7 - asset `LevelWaves_L07` (рівні 7)

`Level` = 7; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 4.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 7.25 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 8.7 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 14 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 10 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L8 - asset `LevelWaves_L08` (рівні 8-9)

`Level` = 8; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 4.95 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 8.25 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 9.9 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.15 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 14 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 20.6 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 10 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L10 - asset `LevelWaves_L10` (рівні 10)

`Level` = 10; `hasBoss` = true; `bossTime` = 20; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter. бос, фаза A x0.7 / фаза B x0.5.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 4 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 20 | 0 (Walker) | 0 | 7.05 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 3 | 20 | 0 | 0 (Walker) | 0 | 9.9 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 4 | 0 | 20 | 1 (Worker) | 0 | 11.75 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 5 | 20 | 0 | 1 (Worker) | 0 | 16.45 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 20 | 2 (Punk) | 0 | 14.1 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 20 | 0 | 2 (Punk) | 0 | 19.75 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 8 | 0 | 20 | 3 (Brute) | 0 | 20 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 9 | 20 | 0 | 3 (Brute) | 0 | 28 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 10 | 0 | 20 | 4 (Exploder) | 0 | 29.4 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 11 | 22 | 0 | 4 (Exploder) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 12 | 0 | 20 | 5 (Spitter) | 0 | 14.3 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 13 | 26 | 0 | 5 (Spitter) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L11 - asset `LevelWaves_L11` (рівні 11)

`Level` = 11; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter. відпочинковий, x0.9.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 5 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 8.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 10 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 25.05 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 20.85 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 16.7 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L12 - asset `LevelWaves_L12` (рівні 12-14)

`Level` = 12; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 5.45 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 7.25 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 8.7 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 18.1 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 14.5 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 14.5 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L15 - asset `LevelWaves_L15` (рівні 15)

`Level` = 15; `hasBoss` = true; `bossTime` = 20; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter. бос, фаза A x0.7 / фаза B x0.5.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 4 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 20 | 0 (Walker) | 0 | 7.75 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 3 | 20 | 0 | 0 (Walker) | 0 | 10.85 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 4 | 0 | 20 | 1 (Worker) | 0 | 10.35 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 5 | 20 | 0 | 1 (Worker) | 0 | 14.5 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 20 | 2 (Punk) | 0 | 12.45 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 20 | 0 | 2 (Punk) | 0 | 17.4 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 8 | 0 | 20 | 3 (Brute) | 0 | 25.9 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 9 | 20 | 0 | 3 (Brute) | 0 | 36.25 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 10 | 0 | 20 | 4 (Exploder) | 0 | 20.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 11 | 22 | 0 | 4 (Exploder) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 12 | 0 | 20 | 5 (Spitter) | 0 | 20.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 13 | 26 | 0 | 5 (Spitter) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L16 - asset `LevelWaves_L16` (рівні 16)

`Level` = 16; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter. відпочинковий, x0.9.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 6.05 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 8.05 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 9.65 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 20.15 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 16.1 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 16.1 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L17 - asset `LevelWaves_L17` (рівні 17-19)

`Level` = 17; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 5.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 8.55 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 8.55 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 14.3 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 14.3 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 14.3 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L20 - asset `LevelWaves_L20` (рівні 20)

`Level` = 20; `hasBoss` = true; `bossTime` = 20; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter. бос, фаза A x0.7 / фаза B x0.5.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 4 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 20 | 0 (Walker) | 0 | 7.65 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 3 | 20 | 0 | 0 (Walker) | 0 | 10.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 4 | 0 | 20 | 1 (Worker) | 0 | 12.25 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 5 | 20 | 0 | 1 (Worker) | 0 | 17.15 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 20 | 2 (Punk) | 0 | 12.25 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 20 | 0 | 2 (Punk) | 0 | 17.15 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 8 | 0 | 20 | 3 (Brute) | 0 | 20.4 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 9 | 20 | 0 | 3 (Brute) | 0 | 28.55 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 10 | 0 | 20 | 4 (Exploder) | 0 | 20.4 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 11 | 22 | 0 | 4 (Exploder) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 12 | 0 | 20 | 5 (Spitter) | 0 | 20.4 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 13 | 26 | 0 | 5 (Spitter) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L21 - asset `LevelWaves_L21` (рівні 21)

`Level` = 21; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter. відпочинковий, x0.9.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 5.5 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 8.8 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 8.8 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 14.7 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 14.7 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 14.7 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L22 - asset `LevelWaves_L22` (рівні 22-24)

`Level` = 22; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 5.85 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 8.2 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 8.2 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 11.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 11.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 11.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L25 - asset `LevelWaves_L25` (рівні 25)

`Level` = 25; `hasBoss` = true; `bossTime` = 20; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter. бос, фаза A x0.7 / фаза B x0.5.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 4 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 20 | 0 (Walker) | 0 | 8.35 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 3 | 20 | 0 | 0 (Walker) | 0 | 11.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 4 | 0 | 20 | 1 (Worker) | 0 | 11.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 5 | 20 | 0 | 1 (Worker) | 0 | 16.35 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 20 | 2 (Punk) | 0 | 11.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 20 | 0 | 2 (Punk) | 0 | 16.35 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 8 | 0 | 20 | 3 (Brute) | 0 | 16.2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 9 | 20 | 0 | 3 (Brute) | 0 | 22.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 10 | 0 | 20 | 4 (Exploder) | 0 | 16.2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 11 | 22 | 0 | 4 (Exploder) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 12 | 0 | 20 | 5 (Spitter) | 0 | 16.2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 13 | 26 | 0 | 5 (Spitter) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L26 - asset `LevelWaves_L26` (рівні 26)

`Level` = 26; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter. відпочинковий, x0.9.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 6.5 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 9.1 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 9.1 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 12.6 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 12.6 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 12.6 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L27 - asset `LevelWaves_L27` (рівні 27-29)

`Level` = 27; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 5.85 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 8.2 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 8.2 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 11.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 11.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 11.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L30 - asset `LevelWaves_L30` (рівні 30)

`Level` = 30; `hasBoss` = true; `bossTime` = 20; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter. бос, фаза A x0.7 / фаза B x0.5.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 4 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 20 | 0 (Walker) | 0 | 8.35 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 3 | 20 | 0 | 0 (Walker) | 0 | 11.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 4 | 0 | 20 | 1 (Worker) | 0 | 11.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 5 | 20 | 0 | 1 (Worker) | 0 | 16.35 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 20 | 2 (Punk) | 0 | 11.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 20 | 0 | 2 (Punk) | 0 | 16.35 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 8 | 0 | 20 | 3 (Brute) | 0 | 16.2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 9 | 20 | 0 | 3 (Brute) | 0 | 22.7 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 10 | 0 | 20 | 4 (Exploder) | 0 | 16.2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 11 | 22 | 0 | 4 (Exploder) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 12 | 0 | 20 | 5 (Spitter) | 0 | 16.2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 13 | 26 | 0 | 5 (Spitter) | 1 | 2 | 1 | 1 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

### L31 (копія L27, не бос) - asset `LevelWaves_L31` (рівні 31+)

`Level` = 31; `hasBoss` = false; `bossTime` = 0; `gates[]` = {startTime 4, duration 6}; {startTime 9, duration 6}; {startTime 14, duration 6}. Види: Walker, Worker, Punk, Brute, Exploder, Spitter.

| # | startTime | duration | kind | count | interval | paceStart | paceEnd | minDistance | maxDistance | distanceStep | lane | spread | pairChance | pairFromProgress |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0 | 0 | 0 (Walker) | 5 | 0 | 1 | 1 | 62 | 67 | 13 | 0 | 1 | 0 | 0.5 |
| 2 | 0 | 0 | 0 (Walker) | 0 | 5.85 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 3 | 0 | 0 | 1 (Worker) | 0 | 8.2 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 4 | 0 | 0 | 2 (Punk) | 0 | 8.2 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0.2 | 0.5 |
| 5 | 0 | 0 | 3 (Brute) | 0 | 11.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 6 | 0 | 0 | 4 (Exploder) | 0 | 11.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |
| 7 | 0 | 0 | 5 (Spitter) | 0 | 11.35 | 1.3 | 0.75 | 92 | 112 | 0 | 0 | 1 | 0 | 0.5 |

Примітка про L31: після L30 asset L30 (з босом) діяв би на всі рівні далі. Asset `LevelWaves_L31` - копія L27 без боса, щоб L31+ не мали боса на кожному рівні. Босів L35+ ця частина не покриває.

## 3. Валідація (модель)

Метод: детермінований розрахунок очікуваної кількості спавнів по секундах за самими даними п.2 (з `SpawnInterval`, `pace`, парами; кожне вікно воріт зупиняє спавн на ~2.5 с (A), на L2 на 4 с). Скрипт одноразовий, у репозиторій не додано.
Припущення: HP ворога = 34 * kind.health * (1 + 0.06 * step); куля 20 dmg, база 91 dps (0.22 с між пострілами); точність 75% (A); перки на L4+ дають x1.4 (низ вилки spec 1.4-1.9); без перків на L1-3.
Апгрейди - жадібна симуляція покупок за економікою spec п.5 (baseCost 40/50/70, growth 1.18, +0.15/+0.15/+0.08 за рівень; 3 монети за вбивство, win 80 + 10 за рівень, бос x1.5; усі рівні проходяться з першої спроби - оптимістично, A). Це дає: L5 ~165 eff dps, L10 ~277 - збігається зі spec п.2.2 (150 / 265).

### 3.1 Вороги і DPS по рівнях

`HP/забіг` = сума HP усіх заспавнених. `avg dps` = HP / активний час стрільби (30 с мінус вікна). `peak dps` = максимум HP, що з'являється за будь-які 6 с, / 6. `eff dps` = очікувана ефективна dps з апгрейдами і перками. `x до бази` = peak / (91 * 0.75 = 68): у скільки разів треба підсилити чисту турель, щоб тримати пік. `peak/eff` > 0.6 = прапорець `важко` (за модельною економікою жоден рівень його не отримує, див. п.4 про оптимістичність моделі).

| L | вороги | HP/забіг | avg dps | peak dps | апгрейди Dmg/FR/Arm | eff dps | x до бази | peak/eff | прапорець |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 12 | 408 | 14 | 23 | 0/0/0 | 68 | x0.3 | 0.33 | - |
| 2 | 16 | 613 | 24 | 26 | 1/0/1 | 78 | x0.4 | 0.34 | - |
| 3 | 16 | 586 | 23 | 25 | 2/0/2 | 89 | x0.4 | 0.29 | - |
| 4 | 21 | 984 | 44 | 57 | 4/0/2 | 153 | x0.8 | 0.37 | - |
| 5 | 10 | 462 | 19 | 31 | 4/1/4 | 165 | x0.5 | 0.19 | бос |
| 6 | 21 | 1040 | 46 | 58 | 5/2/4 | 194 | x0.8 | 0.30 | - |
| 7 | 23 | 1199 | 53 | 66 | 6/2/5 | 211 | x1.0 | 0.31 | - |
| 8 | 23 | 1219 | 54 | 70 | 7/3/5 | 243 | x1.0 | 0.29 | - |
| 9 | 24 | 1320 | 59 | 73 | 7/4/6 | 259 | x1.1 | 0.28 | - |
| 10 | 13 | 744 | 30 | 40 | 8/4/6 | 277 | x0.6 | 0.15 | бос |
| 11 | 23 | 1252 | 56 | 86 | 8/5/8 | 294 | x1.3 | 0.29 | - |
| 12 | 26 | 1578 | 70 | 97 | 9/5/8 | 314 | x1.4 | 0.31 | - |
| 13 | 27 | 1677 | 75 | 100 | 9/6/9 | 332 | x1.5 | 0.30 | - |
| 14 | 27 | 1736 | 77 | 104 | 10/6/9 | 354 | x1.5 | 0.29 | - |
| 15 | 16 | 986 | 40 | 44 | 10/7/10 | 373 | x0.7 | 0.12 | бос |
| 16 | 27 | 1853 | 82 | 111 | 10/8/10 | 392 | x1.6 | 0.28 | - |
| 17 | 28 | 1991 | 88 | 122 | 11/8/11 | 415 | x1.8 | 0.29 | - |
| 18 | 28 | 2052 | 91 | 126 | 11/9/11 | 436 | x1.8 | 0.29 | - |
| 19 | 28 | 2113 | 94 | 130 | 12/9/11 | 460 | x1.9 | 0.28 | - |
| 20 | 16 | 1327 | 54 | 71 | 12/10/11 | 482 | x1.0 | 0.15 | бос |
| 21 | 28 | 2235 | 99 | 137 | 13/10/11 | 507 | x2.0 | 0.27 | - |
| 22 | 30 | 2534 | 113 | 196 | 13/10/13 | 507 | x2.9 | 0.39 | стрибок +40% після відпочинку |
| 23 | 30 | 2601 | 116 | 201 | 13/11/13 | 530 | x3.0 | 0.38 | - |
| 24 | 30 | 2669 | 119 | 207 | 13/11/14 | 530 | x3.0 | 0.39 | - |
| 25 | 16 | 1427 | 58 | 88 | 14/11/14 | 557 | x1.3 | 0.16 | бос |
| 26 | 30 | 2803 | 125 | 156 | 14/12/14 | 581 | x2.3 | 0.27 | - |
| 27 | 30 | 2871 | 128 | 222 | 15/12/14 | 609 | x3.3 | 0.37 | стрибок +40% після відпочинку |
| 28 | 30 | 2938 | 131 | 227 | 15/12/15 | 609 | x3.3 | 0.37 | - |
| 29 | 30 | 3005 | 134 | 233 | 15/12/16 | 609 | x3.4 | 0.38 | - |
| 30 | 16 | 1662 | 68 | 103 | 15/12/16 | 609 | x1.5 | 0.17 | бос |

На босових рівнях `peak` рахується лише до ~32 с (початок бою); адди бою - в п.3.2.

### 3.2 Босові рівні

`TTK` = HP боса / eff dps (чистий час стрільби по босу). Ціль spec п.2.2: 8-14 с. `TTK(половина)` - те саме, якщо гравець купив лише половину модельних апгрейдів (реалістичніше для не ідеального проходження). `boss_hp_mul під 11 с` = 40 * 11 / TTK.

| L | HP боса | eff dps | TTK, с | TTK(половина), с | TTK на чистій базі, с | boss_hp_mul під 11 с | адди 20-32 с |
|---|---|---|---|---|---|---|---|
| 5 | 1850 | 165 | 11.2 | 14.2 | 27 | 39 | 2 |
| 10 | 2421 | 277 | 8.7 | 13.0 | 35 | 50 | 4 |
| 15 | 2666 | 373 | 7.2 | 11.4 | 39 | 62 | 5 |
| 20 | 3237 | 482 | 6.7 | 11.2 | 47 | 65 | 5 |
| 25 | 3482 | 557 | 6.3 | 10.7 | 51 | 70 | 5 |
| 30 | 4053 | 609 | 6.7 | 11.5 | 59 | 66 | 5 |

Вихід: при повній модельній прокачці `boss_hp_mul` = 40 дає ціль 8-14 с лише на L5 (11 с) і L10 (9 с); з L15 TTK 6-7 с, бо HP боса росте лише з `EnemyHealth` (+6% за рівень), а сила гравця - з кожним апгрейдом. Якщо гравець купив лише половину апгрейдів (реалістичніше, п.4), TTK 11-14 с у цілі на всіх босах. Рекомендація: лишити 40, не підганяти наосліп; після Firebase (`boss_killed.time_to_kill`) при медіані < 8 с на L15+ піднімати `boss_hp_mul` до 55 (верх A/B-діапазону) для L15+. Це рішення game-designer, у даних хвиль воно не зашите.

## 4. Прапорці (де рівень може бути занадто важким чи занадто легким)

Загальне: модель оптимістична (всі рівні з першої спроби, точність 75%, без промахів по воротах), тому `peak/eff` 0.3-0.4 - нижня межа. Реальну складність покаже плейтест; нижче - місця, які перевіряти першими.

1. **Вікна воріт злипаються.** Вікна 4-10, 9-15, 14-20 (по 6 с, вікно L2 9 с) перекриваються на 1 с. Якщо гравець не стріляє по воротах, спавн стоїть до 16 з 30 с (4-20), потім ідуть тільки 10 с хвилі: рівень стає *легшим*, але руки не навчаться. Рекомендація для коду: наступне вікно відкривається не раніше закриття попереднього. Дані тут лишено по рішенню людини (4/9/14) і spec (6 с).
2. **Ворота поглинають кулі, спавн стоїть, живі зомбі біжать (spec п.7.1).** Після вікна всі, хто був далі ~45 од. від машини, перетинають площину воріт майже одночасно. Модельний сплеск = (вороги в дорозі за ~3 с) * HP / 2.5 с: L4 ~55 dps, L12 ~90 dps, L22 ~140 dps. Проти чистої бази (68 eff) сплеск перевищує dps уже з L4 (0.8x) і L12+ (1.3x+); проти eff dps з апгрейдами - не вище 0.4. Це перше, що дивитись у плейтесті; важіль - `perk_gate_hits` (RC 4-9) і `perk_window_sec`.
3. **Чиста турель без апгрейдів не тримає пік з L7-8** (peak/база > 1.0 з L7, x3 на L22+). Це закладено: стіна з'являється там, де spec ставить `free_upgrade`. Гравець, що не купує апгрейди, впреться в L7-9 - перевірити конверсію гараж у D1/D3.
4. **Босові TTK скорочуються з 11 с (L5) до ~6.5 с (L15+)** - при повній модельній прокачці бої короткі (до 2 Slam-ударів, spec чекав 2-3 за 8-14 с). Не 'занадто важко', а 'бос не лякає'. При половині модельних апгрейдів TTK 11-14 с - у цілі. Див. п.3.2.
5. **L5 (перший бос) важкий для гравця, що не купував апгрейди.** Бос 1850 HP: на чистій базі TTK ~27 с при stagger 8% (150 HP за 1.2 с телеграфа = 125 dps, база 68-91 dps не збиває удар). Модель припускає 4 рівні Damage + 1 FireRate + 4 Armor (~165 eff dps, stagger досяжний). Цільовий win 65-70% залежить від того, що гравець дійшов до L5 з купленими апгрейдами (економіка дає ~565 монет до L5).
6. **L6 суперечність spec.** L6 і відпочинковий (щільність x0.9), і вхід Exploder (`fromLevel` 6). У даних: Exploder у ній є (interval 11.1, maxAlive 1 до L10 дає не більше одного живого), решта щільності x0.9. Якщо game-designer хоче чистий відпочинок - прибрати рядок 6 (Exploder) з `LevelWaves_L06`, а вхід лишити на L7.
7. **Дебютні види підняті над вагами spec**, щоб новий ворог точно зустрівся гравцю: Brute interval 11 на L4-6 і ~14 на L7-10 (за вагою вийшло б 25-30 с, тобто один Brute наприкінці); Exploder interval 10 на L6-7; Spitter interval 10 на L8-10 (за вагою 16.5). Решта - строго за вагами п.6 (інтервал = 1/(R * вага / сума ваг), R = 0.575 / 0.63 / 0.68 за вороги/с для L4-10 / L11-20 / L21+).
8. **L22 і L27 - найрізкіші стрибки після відпочинку** (пік +40% до L21/L26). Це пилка за задумом (відпочинок x0.9 з попереднім складом, далі повний склад з 3 Brute/Exploder/Spitter), але якщо L22 дасть fail > 40% - зменшити `maxAlive`/інтервал Brute на L22 до 2 шт.
9. **Монети L1.** При 12 вбивствах L1 дає 12*3 + 80 = 116 монет (економіка spec п.5 рахує 140 при 20 вбивствах). Damage (50) + Armor (40) = 90 все одно доступні, `t04_buy_upgrade` не ламається; перевірити текст/ціну в FTUE.
10. **Бос-рівні і `progress`.** Бос-рівень без таймера: `progress` у `EnemySpawner.UpdateSpawning` береться з `_timer.Progress`. Дані на бос-рівнях не залежать від нього (pace 1/1, пар 0), але розробнику потрібно, щоб `elapsed` тік на бос-рівні далі після 30 с (фаза B - `startTime` 20/22/26 без `duration`), а таймер не завершував забіг.
11. **Значення за замовчуванням у коді не збігаються зі spec.** `GameSettings.cs`: `maxEnemies` 25, `timeGame` 20 (spec п.0 вважає 28 і 30 з asset). Модель припускає 30 с і 28; якщо в asset 20 с, `progress` (темп потоків, пари з 50%) рахується від 20 с, а третє вікно воріт (14-20 с) збігається з кінцем забігу. Перевірити asset перед застосуванням.
12. **Пари і `maxAlive`.** Пари тільки у Walker/Worker/Punk. Понад ліміт Exploder/Spitter стає Walker (`Enemy.IsCrowded`), тож реальна частка Walker трохи вища за дані.

## 5. Як застосувати (follow-up, не в цій задачі)

1. `developer-junior`: у `ConfigBuilder.FillWaves` (editor-only) розширити `Setup` до `Setup(level, waves, hasBoss, bossTime, gates)` і створити 22 asset `LevelWaves_Lxx` з п.2 (поля вводити 1 в 1); `WaveCatalog.Levels` = усі 22 за зростанням `Level`. Існуючі asset L01-L10 не перезаписуються (правило FillWaves), тому спершу видалити їх або вписати дані руками.
2. Код (developer-middle): наступне вікно воріт не відкривати до закриття попереднього (п.4, 1); `EnemySpawner` не має покладатися на `progress` на бос-рівнях (п.4, 10); перевірити `timeGame`/`maxEnemies` в asset (п.4, 11).
3. Після 100+ забігів на L1-10: перерахувати п.3 з реальними `level_fail` / `boss_killed` і підігнати R (`interval` потоків) та `boss_hp_mul`.
