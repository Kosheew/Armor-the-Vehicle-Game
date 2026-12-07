namespace ArmorRush.Gameplay
{
    /// <summary>The step_id strings of the tutorial_step event.</summary>
    public static class FtueStepIds
    {
        public static string Of(FtueStep step)
        {
            switch (step)
            {
                case FtueStep.Run1Start: return "run1_start";
                case FtueStep.HintAimShown: return "hint_aim_shown";
                case FtueStep.FirstKill: return "first_kill";
                case FtueStep.Run1Win: return "run1_win";
                case FtueStep.GarageHintShown: return "garage_hint_shown";
                case FtueStep.FirstUpgrade: return "first_upgrade";
                case FtueStep.Run2Start: return "run2_start";
                case FtueStep.FirstGateShown: return "first_gate_shown";
                case FtueStep.FirstPerkPicked: return "first_perk_picked";
                default: return "run3_win";
            }
        }
    }
}
