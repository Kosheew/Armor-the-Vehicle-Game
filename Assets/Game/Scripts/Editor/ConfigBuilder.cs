using System.Collections.Generic;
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
        private const string GameSettingsPath = "Assets/Game/Configs/Gameplay/Game Settings.asset";

        // Batchmode entry: -executeMethod ArmorRush.EditorTools.ConfigBuilder.Build
        [MenuItem("Armor Rush/Create Configs")]
        public static void Build() => CreateMissing();

        public static void CreateMissing()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            if (!File.Exists($"{Folder}/MetaConfig.asset"))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MetaConfig>(), $"{Folder}/MetaConfig.asset");

            FillEconomy();
            FillSoundConfig();
            PerkConfigBuilder.CreateMissing();
            FillWaves();
            FillGameSettings();
            AssetDatabase.SaveAssets();
        }

        // The economy is a design table (the defaults of MetaConfig) until Remote Config takes it over (T-032):
        // every run writes it into the asset, so edit MetaConfig.cs, not the asset.
        private static void FillEconomy()
        {
            var config = AssetDatabase.LoadAssetAtPath<MetaConfig>($"{Folder}/MetaConfig.asset");
            var defaults = ScriptableObject.CreateInstance<MetaConfig>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(defaults), config);
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(config);
        }

        // The waves are generated data (Docs/Design/waves-1-30.md, typed in WaveTables): every run OVERWRITES the
        // LevelWaves assets, so edit WaveTables, not the assets. Assets not in the table (like the old L09) are deleted.
        internal static void FillWaves()
        {
            string folder = $"{Folder}/Waves";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            var entries = WaveTables.All().OrderBy(entry => entry.Level).ToList();
            var levels = new LevelWaves[entries.Count];
            var wanted = new HashSet<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                string path = $"{folder}/LevelWaves_L{entry.Level:00}.asset";
                wanted.Add(path);
                var asset = AssetDatabase.LoadAssetAtPath<LevelWaves>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<LevelWaves>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                asset.Setup(entry.Level, entry.Waves, entry.HasBoss, entry.HasBoss ? WaveTables.BossSeconds : 0f, entry.Gates, entry.BossHpMul);
                EditorUtility.SetDirty(asset);
                levels[i] = asset;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:LevelWaves", new[] { folder }))
            {
                string stale = AssetDatabase.GUIDToAssetPath(guid);
                if (!wanted.Contains(stale)) AssetDatabase.DeleteAsset(stale);
            }

            string catalogPath = $"{Folder}/WaveCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<WaveCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<WaveCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }

            catalog.Setup(levels);
            EditorUtility.SetDirty(catalog);
        }

        // Human decision 2026-12-06: a run lasts 30 s and up to 28 zombies are alive at once.
        private static void FillGameSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GameSettings>(GameSettingsPath);
            if (settings == null)
            {
                Debug.LogWarning($"[ArmorRush] No GameSettings at {GameSettingsPath}");
                return;
            }

            var serialized = new SerializedObject(settings);
            serialized.FindProperty("timeGame").floatValue = 30f;
            serialized.FindProperty("maxEnemies").intValue = 28;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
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

            // Levelled by the loudest 50 ms of every clip: shots stay under blasts and hits on the car, the music
            // of all places plays at one loudness (about -24 dB RMS), the engine hums under it.
            var wanted = new[]
            {
                Entry(SoundId.Click, "click", SoundType.Ui, 0.7f, 0.04f, 0.03f, 90),
                Entry(SoundId.Shot, "shot", SoundType.Sfx, 0.2f, 0.07f, 0.07f, 200),
                Entry(SoundId.Hit, "hit", SoundType.Sfx, 0.3f, 0.07f, 0.14f, 180),
                Entry(SoundId.Kill, "kill", SoundType.Sfx, 0.48f, 0.09f, 0.12f, 140),
                Entry(SoundId.CarHit, "car_hit", SoundType.Sfx, 0.6f, 0.12f, 0.08f, 60),
                Entry(SoundId.Explosion, "explosion", SoundType.Sfx, 0.7f, 0.3f, 0f, 20),
                Entry(SoundId.Win, "win", SoundType.Ui, 0.85f, 0.5f, 0f, 10),
                Entry(SoundId.Lose, "lose", SoundType.Ui, 0.8f, 0.5f, 0f, 10),
                Entry(SoundId.Coin, "coin", SoundType.Ui, 0.5f, 0.07f, 0.02f, 100),
                Entry(SoundId.PopupOpen, "popup_open", SoundType.Ui, 0.6f, 0.15f, 0f, 80),
                Entry(SoundId.Upgrade, "upgrade", SoundType.Ui, 0.85f, 0.08f, 0.02f, 40),
                Entry(SoundId.NewPart, "new_part", SoundType.Ui, 0.9f, 0.2f, 0f, 30),
                Entry(SoundId.Denied, "denied", SoundType.Ui, 0.6f, 0.1f, 0f, 90),
                Entry(SoundId.Whoosh, "whoosh", SoundType.Ui, 0.45f, 0.1f, 0.04f, 90),
                Entry(SoundId.EngineStart, "engine_start", SoundType.Sfx, 0.45f, 0.5f, 0f, 30),
                Entry(SoundId.DoorClose, "door_close", SoundType.Ui, 0.55f, 0.2f, 0f, 30),
                Entry(SoundId.DoorOpen, "door_open", SoundType.Ui, 0.55f, 0.2f, 0f, 40),
                Entry(SoundId.EngineLoop, "engine_loop", SoundType.Ambience, 0.13f, 0f, 0f, 0),
                Entry(SoundId.MenuMusic, "menu_music", SoundType.Music, 0.75f, 0f, 0f, 0),
                Entry(SoundId.GameMusic, "music", SoundType.Music, 0.34f, 0f, 0f, 0),
                Entry(SoundId.ShotgunShot, "shotgun_shot", SoundType.Sfx, 0.28f, 0.1f, 0.05f, 190),
                Entry(SoundId.RocketShot, "rocket_shot", SoundType.Sfx, 0.32f, 0.1f, 0.05f, 190),
                Entry(SoundId.Blast, "blast", SoundType.Sfx, 0.42f, 0.14f, 0.08f, 100),
                Entry(SoundId.ShieldHit, "shield_hit", SoundType.Sfx, 0.3f, 0.08f, 0.1f, 180),
                Entry(SoundId.ShieldBreak, "shield_break", SoundType.Sfx, 0.4f, 0.1f, 0.05f, 110),
                Entry(SoundId.Scream, "scream", SoundType.Sfx, 0.3f, 3f, 0.06f, 120),
                Entry(SoundId.Spit, "spit", SoundType.Sfx, 0.5f, 0.1f, 0.1f, 130),
                Entry(SoundId.SwarmBurst, "swarm_burst", SoundType.Sfx, 0.45f, 0.15f, 0.06f, 110),
                Entry(SoundId.BossRoar, "boss_roar", SoundType.Sfx, 0.7f, 1f, 0f, 15),
                Entry(SoundId.BossWindUp, "boss_windup", SoundType.Sfx, 0.55f, 0.3f, 0f, 25),
                Entry(SoundId.BossStagger, "boss_stagger", SoundType.Sfx, 0.6f, 0.3f, 0f, 25),
                Entry(SoundId.DesertMusic, "music_desert", SoundType.Music, 0.34f, 0f, 0f, 0),
                Entry(SoundId.SnowMusic, "music_snow", SoundType.Music, 0.4f, 0f, 0f, 0),
                Entry(SoundId.NightMusic, "music_night", SoundType.Music, 0.3f, 0f, 0f, 0),
                Entry(SoundId.FireMusic, "music_fire", SoundType.Music, 0.25f, 0f, 0f, 0),
                Entry(SoundId.BossMusic, "music_boss", SoundType.Music, 0.27f, 0f, 0f, 0)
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
