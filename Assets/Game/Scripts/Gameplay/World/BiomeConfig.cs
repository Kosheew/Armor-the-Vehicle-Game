using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>One place the road goes through: how it looks, sounds and what is special about it.</summary>
    [CreateAssetMenu(fileName = "Biome", menuName = "Settings/Biome")]
    public class BiomeConfig : ScriptableObject
    {
        public string title;
        public BiomeRule rule;
        public SoundId music = SoundId.GameMusic;

        [Header("Road")]
        [Tooltip("The first tile is the calm one the car starts on")]
        public Mesh[] tiles;
        [Tooltip("Props, road, roadside")]
        public Material[] materials;

        [Header("Light")]
        public Color haze = Color.white;
        public float hazeStart = 90f;
        public float hazeEnd = 240f;
        public Color ambientSky = Color.gray;
        public Color ambientSide = Color.gray;
        public Color ambientGround = Color.gray;
        public Color sun = Color.white;
        public float sunPower = 2f;
        public Vector3 sunAngles = new Vector3(50f, -30f, 0f);

        [Header("Driving")]
        public Color dust = Color.white;
    }
}
