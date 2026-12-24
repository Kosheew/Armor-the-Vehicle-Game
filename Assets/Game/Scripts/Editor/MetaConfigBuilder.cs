using System.IO;
using ArmorRush.Meta;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>Creates the hub configs with their default values; an existing asset is never touched.</summary>
    public static class MetaConfigBuilder
    {
        private const string Folder = "Assets/Game/Resources/Configs";

        [MenuItem("Armor Rush/Create Hub Configs")]
        public static void Build()
        {
            CreateMissing<ChestConfig>();
            CreateMissing<ShopConfig>();
            CreateMissing<WheelConfig>();
            CreateMissing<DailyTasksConfig>();
            CreateMissing<RankConfig>();
            CreateMissing<RoadConfig>();
            CreateMissing<PassConfig>();
            AssetDatabase.SaveAssets();
        }

        private static void CreateMissing<T>() where T : ScriptableObject
        {
            string path = $"{Folder}/{typeof(T).Name}.asset";
            if (!File.Exists(path)) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<T>(), path);
        }
    }
}
