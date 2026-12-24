using UnityEngine;

namespace ArmorRush.Meta
{
    [CreateAssetMenu(fileName = "WheelConfig", menuName = "Settings/WheelConfig")]
    public class WheelConfig : ScriptableObject
    {
        public int unlockLevel = 5;
        public float freeEveryHours = 12f;
        public int adSpinsPerDay = 3;

        [Tooltip("Clockwise from the top of the wheel")]
        public WheelSegment[] segments =
        {
            new WheelSegment { reward = new Reward(150), weight = 21 },
            new WheelSegment { reward = new Reward(100), weight = 25 },
            new WheelSegment { reward = new Reward(0, 1), weight = 5 },
            new WheelSegment { reward = new Reward(300), weight = 10 },
            new WheelSegment { reward = new Reward(0, 1), weight = 5 },
            new WheelSegment { reward = new Reward(75), weight = 28 },
            new WheelSegment { reward = new Reward(1000), weight = 1 },
            new WheelSegment { reward = new Reward(0, 1), weight = 5 }
        };
    }
}
