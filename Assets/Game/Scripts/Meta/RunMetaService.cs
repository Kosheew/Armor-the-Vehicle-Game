namespace ArmorRush.Meta
{
    /// <summary>Carries a finished run into the hub: stars, chest, tasks, ranks and the pass.</summary>
    public class RunMetaService
    {
        private readonly RoadService _road;
        private readonly ChestService _chest;
        private readonly DailyTasksService _tasks;
        private readonly RankService _ranks;
        private readonly SeasonPassService _pass;

        public RunMetaService(RoadService road, ChestService chest, DailyTasksService tasks, RankService ranks,
            SeasonPassService pass)
        {
            _road = road;
            _chest = chest;
            _tasks = tasks;
            _ranks = ranks;
            _pass = pass;
        }

        public float ReplayCoins => _road.Config.replayCoins;

        public void PerkPicked() => _tasks.Add(DailyTaskKind.PickPerks, 1);

        public RunGains Finish(RunResult run)
        {
            _tasks.Add(DailyTaskKind.PlayRuns, 1);
            _tasks.Add(DailyTaskKind.KillZombies, run.Kills);
            _tasks.Add(DailyTaskKind.EarnRunCoins, run.Coins);
            if (!run.Won) return new RunGains();

            var config = _road.Config;
            if (run.Event)
            {
                return new RunGains
                {
                    Stars = RoadRules.Stars(run.HealthShare, run.Revived, run.Boss, run.Slammed, config.twoStarHealth,
                        config.threeStarHealth)
                };
            }

            _tasks.Add(DailyTaskKind.WinLevels, 1);
            if (run.Boss) _tasks.Add(DailyTaskKind.BeatBosses, 1);
            if (run.HealthShare >= config.threeStarHealth) _tasks.Add(DailyTaskKind.WinHealthy, 1);

            var gains = new RunGains
            {
                Stars = RoadRules.Stars(run.HealthShare, run.Revived, run.Boss, run.Slammed, config.twoStarHealth,
                    config.threeStarHealth)
            };
            gains.NewStars = _road.AddStars(run.Level, gains.Stars);
            gains.PassPoints = _pass.AddWinPoints(run.Boss, gains.Stars == 3 && gains.NewStars > 0, run.Replay);
            if (run.Replay) return gains;

            gains.ChestReady = _chest.AddWin();
            gains.RankPoints = _ranks.AddWin(run.Boss);
            return gains;
        }
    }
}
