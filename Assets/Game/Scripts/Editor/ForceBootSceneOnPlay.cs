using UnityEditor;
using UnityEditor.SceneManagement;

namespace ArmorRush.EditorTools
{
    /// <summary>Play always starts from Boot, whatever scene is open.</summary>
    [InitializeOnLoad]
    internal static class ForceBootSceneOnPlay
    {
        static ForceBootSceneOnPlay()
        {
            EditorApplication.delayCall += () =>
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Game/Scenes/Boot.unity");
        }
    }
}
