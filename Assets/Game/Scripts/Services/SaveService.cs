using System;
using System.IO;
using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>One JSON file, written atomically with a backup. Never throws into the game.</summary>
    public class SaveService
    {
        private readonly string _path;

        public SaveData Data { get; }

        public SaveService(string path)
        {
            _path = path;
            Data = Read(_path) ?? Read(_path + ".bak") ?? new SaveData();
        }

        public void Save()
        {
            try
            {
                string temp = _path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(Data));

                if (File.Exists(_path)) File.Replace(temp, _path, _path + ".bak");
                else File.Move(temp, _path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Could not write the save file: {e.Message}");
            }
        }

        private static SaveData Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;

                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data == null) return null;

                data.level = Math.Max(1, data.level);
                data.coins = Math.Max(0, data.coins);
                SaveMigration.Upgrade(data);
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Could not read {Path.GetFileName(path)}: {e.Message}");
                return null;
            }
        }
    }
}
