using System;
using ArmorRush.Meta;

namespace ArmorRush.UI
{
    /// <summary>One showing of a reward: what is given, what is written and what the buttons do.</summary>
    public class RewardShow
    {
        public RewardKind Kind;
        public string Title;
        /// <summary>The line under the amount; empty names what is given.</summary>
        public string Caption;
        public Reward Reward;
        /// <summary>Gives the reward when the player opens it. Null when it was given before the show.</summary>
        public Func<Reward> Open;
        public int Stars;
        /// <summary>Starts by itself, without the open button.</summary>
        public bool AutoOpen;

        public string Upper;
        public Func<bool> UpperReady;
        public Action UpperTap;
        public Action Closed;
    }
}
