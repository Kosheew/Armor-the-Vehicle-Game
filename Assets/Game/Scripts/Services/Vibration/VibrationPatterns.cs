namespace ArmorRush.Services
{
    public enum ImpactStyle
    {
        Selection,
        Light,
        Medium,
        Heavy,
        Success,
        Failure
    }

    /// <summary>One pattern: Android waveform (off, on, off, on... ms with an amplitude each) and the iOS equivalent.</summary>
    public sealed class VibrationPattern
    {
        public readonly long[] Timings;
        public readonly int[] Amplitudes;
        public readonly ImpactStyle Fallback;
        public readonly bool Strong;
        public readonly float MinInterval;
        public readonly float Seconds;

        public VibrationPattern(long[] timings, int[] amplitudes, ImpactStyle fallback, bool strong = false,
            float minInterval = 0.05f)
        {
            Timings = timings;
            Amplitudes = amplitudes;
            Fallback = fallback;
            Strong = strong;
            MinInterval = minInterval;
            long total = 0;
            foreach (long time in timings) total += time;
            Seconds = total / 1000f;
        }
    }

    public static class VibrationPatterns
    {
        private static readonly VibrationPattern Selection = Pulse(12, 70, ImpactStyle.Selection);
        private static readonly VibrationPattern Light = Pulse(18, 100, ImpactStyle.Light);
        private static readonly VibrationPattern Medium = Pulse(30, 150, ImpactStyle.Medium);
        private static readonly VibrationPattern Heavy = Pulse(60, 230, ImpactStyle.Heavy, true);
        private static readonly VibrationPattern Success =
            Wave(new long[] { 0, 25, 70, 45 }, new[] { 0, 130, 0, 220 }, ImpactStyle.Success);
        private static readonly VibrationPattern Failure =
            Wave(new long[] { 0, 60, 60, 60, 60, 110 }, new[] { 0, 200, 0, 150, 0, 120 }, ImpactStyle.Failure);
        // Quick repeats are dropped, so mowing down a crowd stays a patter and not a buzz.
        private static readonly VibrationPattern Kill = Pulse(14, 90, ImpactStyle.Light, false, 0.16f);
        private static readonly VibrationPattern CarHit =
            Wave(new long[] { 0, 35, 30, 45 }, new[] { 0, 210, 0, 150 }, ImpactStyle.Heavy, 0.18f);
        private static readonly VibrationPattern Explosion =
            Wave(new long[] { 0, 90, 20, 80, 40, 120, 60, 140 }, new[] { 0, 255, 0, 220, 0, 160, 0, 80 }, ImpactStyle.Failure);
        private static readonly VibrationPattern Triumph =
            Wave(new long[] { 0, 30, 80, 30, 80, 40, 90, 140 }, new[] { 0, 120, 0, 160, 0, 200, 0, 255 }, ImpactStyle.Success);
        private static readonly VibrationPattern Upgrade =
            Wave(new long[] { 0, 20, 45, 25, 45, 70 }, new[] { 0, 100, 0, 160, 0, 255 }, ImpactStyle.Success);
        private static readonly VibrationPattern EngineStart =
            Wave(new long[] { 0, 40, 30, 40, 25, 45, 20, 60, 10, 160 }, new[] { 0, 70, 0, 100, 0, 130, 0, 170, 0, 210 },
                ImpactStyle.Medium);
        private static readonly VibrationPattern DoorSlam =
            Wave(new long[] { 0, 55, 70, 20 }, new[] { 0, 240, 0, 110 }, ImpactStyle.Heavy);
        private static readonly VibrationPattern Coin =
            Wave(new long[] { 0, 12, 40, 18 }, new[] { 0, 80, 0, 140 }, ImpactStyle.Light);

        public static VibrationPattern Get(VibrationId id)
        {
            switch (id)
            {
                case VibrationId.Selection: return Selection;
                case VibrationId.Medium: return Medium;
                case VibrationId.Heavy: return Heavy;
                case VibrationId.Success: return Success;
                case VibrationId.Failure: return Failure;
                case VibrationId.Kill: return Kill;
                case VibrationId.CarHit: return CarHit;
                case VibrationId.Explosion: return Explosion;
                case VibrationId.Triumph: return Triumph;
                case VibrationId.Upgrade: return Upgrade;
                case VibrationId.EngineStart: return EngineStart;
                case VibrationId.DoorSlam: return DoorSlam;
                case VibrationId.Coin: return Coin;
                default: return Light;
            }
        }

        private static VibrationPattern Pulse(long ms, int amplitude, ImpactStyle fallback, bool strong = false,
            float minInterval = 0.05f) =>
            new VibrationPattern(new[] { 0L, ms }, new[] { 0, amplitude }, fallback, strong, minInterval);

        private static VibrationPattern Wave(long[] timings, int[] amplitudes, ImpactStyle fallback, float minInterval = 0.05f) =>
            new VibrationPattern(timings, amplitudes, fallback, true, minInterval);
    }
}
