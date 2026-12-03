namespace ArmorRush.Gameplay
{
    /// <summary>A run that was asked for but waits for the camera to get behind the car.</summary>
    public class RunIntro
    {
        public bool Pending { get; private set; }
        public bool Started { get; set; }

        public void Begin()
        {
            Pending = true;
            Started = false;
        }

        public void Finish() => Pending = false;
    }
}
