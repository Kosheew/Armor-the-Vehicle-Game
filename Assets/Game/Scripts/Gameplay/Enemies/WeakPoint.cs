using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>A place the weak spot of a boss can jump to: a bone, and the offset from it on a boss of size 1.</summary>
    public readonly struct WeakPoint
    {
        public readonly string Bone;
        public readonly Vector3 Offset;

        public WeakPoint(string bone, float x, float y, float z)
        {
            Bone = bone;
            Offset = new Vector3(x, y, z);
        }
    }
}
