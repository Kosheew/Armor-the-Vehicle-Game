using System.IO;
using ArmorRush.Meta;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    internal static class ConfigBuilder
    {
        private const string Folder = "Assets/Game/Resources/Configs";

        public static void CreateMissing()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            if (!File.Exists($"{Folder}/MetaConfig.asset"))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MetaConfig>(), $"{Folder}/MetaConfig.asset");

            if (!File.Exists($"{Folder}/SoundConfig.asset"))
            {
                var config = ScriptableObject.CreateInstance<SoundConfig>();
                config.sounds = new[]
                {
                    Entry(SoundId.Click, "click", 0.6f, 0.05f, 0f),
                    Entry(SoundId.Shot, "shot", 0.25f, 0.08f, 0.08f),
                    Entry(SoundId.Hit, "hit", 0.35f, 0.06f, 0.12f),
                    Entry(SoundId.Kill, "kill", 0.55f, 0.07f, 0.1f),
                    Entry(SoundId.CarHit, "car_hit", 0.8f, 0.12f, 0.08f),
                    Entry(SoundId.Explosion, "explosion", 0.9f, 0.3f, 0f),
                    Entry(SoundId.Win, "win", 0.8f, 0.5f, 0f),
                    Entry(SoundId.Lose, "lose", 0.8f, 0.5f, 0f),
                    Entry(SoundId.Coin, "coin", 0.7f, 0.05f, 0f)
                };
                config.music = Clip("music");
                AssetDatabase.CreateAsset(config, $"{Folder}/SoundConfig.asset");
            }

            AssetDatabase.SaveAssets();
        }

        private static SoundConfig.Entry Entry(SoundId id, string clip, float volume, float interval, float pitch)
        {
            return new SoundConfig.Entry { id = id, clip = Clip(clip), volume = volume, minInterval = interval, pitchSpread = pitch };
        }

        private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Game/Audio/{name}.wav");
    }
}
