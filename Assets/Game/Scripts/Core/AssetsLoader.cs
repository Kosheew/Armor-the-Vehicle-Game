using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArmorRush.Core
{
    /// <summary>
    /// ScriptableObject configs from <c>Resources/Configs</c> (and <c>Resources/Resource</c>), indexed by type.
    /// Installers bind configs through it: <c>FromMethod(_ =&gt; AssetsLoader.Get&lt;T&gt;(nameof(T)))</c>.
    /// </summary>
    public static class AssetsLoader
    {
        private static readonly string[] Subfolders = { "Configs", "Resource" };

        private static Dictionary<Type, List<ScriptableObject>> _byType;

        public static void Reload()
        {
            _byType = new Dictionary<Type, List<ScriptableObject>>();

            foreach (string subfolder in Subfolders)
            {
                foreach (ScriptableObject asset in Resources.LoadAll<ScriptableObject>(subfolder))
                {
                    Type type = asset.GetType();
                    if (!_byType.TryGetValue(type, out List<ScriptableObject> list))
                        _byType[type] = list = new List<ScriptableObject>();
                    list.Add(asset);
                }
            }
        }

        public static IReadOnlyList<T> GetAll<T>() where T : ScriptableObject
        {
            EnsureLoaded();

            var result = new List<T>();
            foreach (KeyValuePair<Type, List<ScriptableObject>> kvp in _byType)
            {
                if (typeof(T).IsAssignableFrom(kvp.Key))
                    result.AddRange(kvp.Value.Cast<T>());
            }
            return result;
        }

        /// <summary>The asset of type T named <paramref name="name"/>; null (and an error in the log) if missing.</summary>
        public static T Get<T>(string name) where T : ScriptableObject
        {
            T asset = GetAll<T>().FirstOrDefault(a => a.name == name);
            if (asset == null)
                Debug.LogError($"[AssetsLoader] {typeof(T).Name} '{name}' not found in Resources/{string.Join(", Resources/", Subfolders)}");
            return asset;
        }

        public static T Load<T>(string path) where T : UnityEngine.Object => Resources.Load<T>(path);

        private static void EnsureLoaded()
        {
            if (_byType == null)
                Reload();
        }

#if UNITY_EDITOR
        // Enter Play Mode without a domain reload keeps statics: drop the cache so edited configs are re-read.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => _byType = null;
#endif
    }
}
