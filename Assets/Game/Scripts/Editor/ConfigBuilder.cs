using System.IO;
using System.Linq;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.Services;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace ArmorRush.EditorTools
{
    internal static class ConfigBuilder
    {
        private const string Folder = "Assets/Game/Resources/Configs";

        // Batchmode entry: -executeMethod ArmorRush.EditorTools.ConfigBuilder.Build
        [MenuItem("Armor Rush/Create Configs")]
        public static void Build() => CreateMissing();

        public static void CreateMissing()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            if (!File.Exists($"{Folder}/MetaConfig.asset"))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MetaConfig>(), $"{Folder}/MetaConfig.asset");

            FillSoundConfig();
            PerkConfigBuilder.CreateMissing();
            FillWaves();
            AssetDatabase.SaveAssets();
        }

        // Levels 1-10 get the waves the game had before they became data. Existing assets are never overwritten.
        private static void FillWaves()
        {
            string folder = $"{Folder}/Waves";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            var levels = new LevelWaves[10];
            for (int i = 0; i < levels.Length; i++)
            {
                string path = $"{folder}/LevelWaves_L{i + 1:00}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<LevelWaves>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<LevelWaves>();
                    asset.Setup(i + 1, DefaultWaves());
                    AssetDatabase.CreateAsset(asset, path);
                }

                levels[i] = asset;
            }

            string catalogPath = $"{Folder}/WaveCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<WaveCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<WaveCatalog>();
                catalog.Setup(levels);
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }
        }

        // The old hard-coded spawner: a thin first wave of 5, then a stream that speeds up, with pairs in the second half.
        private static WaveConfig[] DefaultWaves()
        {
            return new[]
            {
                new WaveConfig { minDistance = 62f, maxDistance = 67f, distanceStep = 13f, count = 5 },
                new WaveConfig
                {
                    interval = 0.95f, paceStart = 1.45f, paceEnd = 0.68f, minDistance = 92f, maxDistance = 112f,
                    pairChance = 0.2f, pairFromProgress = 0.5f
                }
            };
        }

        // Only missing sounds are added, so volumes tuned by hand survive a rebuild.
        private static void FillSoundConfig()
        {
            string path = $"{Folder}/SoundConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<SoundConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SoundConfig>();
                AssetDatabase.CreateAsset(config, path);
            }

            var wanted = new[]
            {
                Entry(SoundId.Click, "click", SoundType.Ui, 0.7f, 0.04f, 0.03f, 90),
                Entry(SoundId.Shot, "shot", SoundType.Sfx, 0.22f, 0.07f, 0.07f, 200),
                Entry(SoundId.Hit, "hit", SoundType.Sfx, 0.3f, 0.06f, 0.14f, 180),
                Entry(SoundId.Kill, "kill", SoundType.Sfx, 0.6f, 0.07f, 0.12f, 140),
                Entry(SoundId.CarHit, "car_hit", SoundType.Sfx, 0.85f, 0.12f, 0.08f, 60),
                Entry(SoundId.Explosion, "explosion", SoundType.Sfx, 0.95f, 0.3f, 0f, 20),
                Entry(SoundId.Win, "win", SoundType.Ui, 0.85f, 0.5f, 0f, 10),
                Entry(SoundId.Lose, "lose", SoundType.Ui, 0.8f, 0.5f, 0f, 10),
                Entry(SoundId.Coin, "coin", SoundType.Ui, 0.5f, 0.07f, 0.02f, 100),
                Entry(SoundId.PopupOpen, "popup_open", SoundType.Ui, 0.6f, 0.15f, 0f, 80),
                Entry(SoundId.Upgrade, "upgrade", SoundType.Ui, 0.85f, 0.08f, 0.02f, 40),
                Entry(SoundId.NewPart, "new_part", SoundType.Ui, 0.9f, 0.2f, 0f, 30),
                Entry(SoundId.Denied, "denied", SoundType.Ui, 0.6f, 0.1f, 0f, 90),
                Entry(SoundId.Whoosh, "whoosh", SoundType.Ui, 0.55f, 0.1f, 0.04f, 90),
                Entry(SoundId.EngineStart, "engine_start", SoundType.Sfx, 0.7f, 0.5f, 0f, 30),
                Entry(SoundId.DoorClose, "door_close", SoundType.Ui, 0.8f, 0.2f, 0f, 30),
                Entry(SoundId.DoorOpen, "door_open", SoundType.Ui, 0.55f, 0.2f, 0f, 40),
                Entry(SoundId.EngineLoop, "engine_loop", SoundType.Ambience, 0.22f, 0f, 0f, 0),
                Entry(SoundId.MenuMusic, "menu_music", SoundType.Music, 0.4f, 0f, 0f, 0),
                Entry(SoundId.GameMusic, "music", SoundType.Music, 0.32f, 0f, 0f, 0)
            };
            config.sounds = wanted.Select(entry => config.sounds.FirstOrDefault(old => old.id == entry.id && old.clip != null) ?? entry)
                .ToArray();

            var groups = AssetDatabase.LoadAllAssetsAtPath("Assets/Game/Audio/Main.mixer").OfType<AudioMixerGroup>().ToList();
            config.musicGroup = groups.FirstOrDefault(g => g.name == "Music");
            config.sfxGroup = groups.FirstOrDefault(g => g.name == "SFX");
            config.uiGroup = groups.FirstOrDefault(g => g.name == "UI");
            config.ambienceGroup = groups.FirstOrDefault(g => g.name == "Ambience");
            EditorUtility.SetDirty(config);
        }

        private static SoundConfig.Entry Entry(SoundId id, string clip, SoundType type, float volume, float interval,
            float pitch, int priority)
        {
            return new SoundConfig.Entry
            {
                id = id, clip = Clip(clip), type = type, volume = volume, minInterval = interval, pitchSpread = pitch,
                priority = priority
            };
        }

        private static AudioClip Clip(string name)
        {
            foreach (var extension in new[] { "wav", "ogg" })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Game/Audio/{name}.{extension}");
                if (clip != null) return clip;
            }

            Debug.LogWarning($"[ArmorRush] No audio clip '{name}'");
            return null;
        }
    }
}
