- time: 2026-12-06T16:25:50.286Z · trigger: auto
- branch: feature/ATV-27-boss
- tasks in progress:
- [~] T-027 Boss every 5th level: scaled Brute, one telegraphed attack, boss HP bar, kill-to-win instead of timer, revive works · @developer-middle · after T-018, T-020, T-022 · $2.50
  - size: M — scaled existing zombie, one attack; UI per T-020 section 3
  - human decisions 2026-12-06: gate windows at 4/9/14 s (boss spawns 20 s), boss_stagger_pct stays 8% (L5 needs upgrades), Reroll bottom above ArmorPanel, 2 gates on L2 (finger on left)
  - key: ATV-27
  - started by lead 2026-12-06 on feature/ATV-27-boss
- changed files:
M .claude/hub/events.jsonl
 M .claude/hub/runs.jsonl
 M .claude/hub/threads.json
 M Assets/Game/Scripts/Gameplay/Enemies/Enemy.cs
 M Assets/Game/Scripts/Gameplay/Enemies/EnemyAbility.cs
 M Assets/Game/Scripts/Gameplay/Enemies/EnemyBehavior.cs
 M Assets/Game/Scripts/Gameplay/Enemies/EnemySpawner.cs
 M Assets/Game/Scripts/Gameplay/Session/GameSession.cs
 M Assets/Game/Scripts/Gameplay/Session/TimerModel.cs
 M Assets/Game/Scripts/Gameplay/Settings/EnemySettings.cs
 M Assets/Game/Scripts/Installers/Scene/GameSceneInstaller.cs
 M Assets/Game/Scripts/Meta/MetaConfig.cs
 M Assets/Game/Scripts/Meta/ProgressService.cs
 M Assets/Game/Scripts/Services/Pool/IPoolService.cs
 M Assets/Game/Scripts/UI/OutOfArmorPopup.cs
 M Assets/Game/Scripts/UI/UIRoot.cs
 M Assets/Game/Scripts/UI/WinOverlay.cs
 M TASKS.md
?? .claude/hub/logs/
?? .claude/hub/snapshots/
?? Assets/Game/Scripts/Gameplay/Enemies/BossBehaviour.cs
?? Assets/Game/Scripts/Gameplay/Enemies/BossConstants.cs
?? Assets/Game/Scripts/Gameplay/Enemies/BossRun.cs
?? Assets/Game/Scripts/Gameplay/Enemies/SlamZone.cs
?? Assets/Game/Scripts/UI/BossHud.cs
?? Docs/Design/waves-1-30.md
