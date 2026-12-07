namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The tutorial_step markers of the event plan, in funnel order. The value is the bit in
    /// <see cref="ArmorRush.Services.SaveData.ftueSteps"/>, so new steps are only ever added at the end.
    /// </summary>
    public enum FtueStep
    {
        Run1Start = 0,
        HintAimShown = 1,
        FirstKill = 2,
        Run1Win = 3,
        GarageHintShown = 4,
        FirstUpgrade = 5,
        Run2Start = 6,
        FirstGateShown = 7,
        FirstPerkPicked = 8,
        Run3Win = 9
    }
}
