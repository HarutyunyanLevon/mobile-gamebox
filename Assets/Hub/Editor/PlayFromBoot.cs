using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Gamebox.Hub.Editor
{
    // Play always starts in the Boot scene, whatever scene is open: the others need its shared systems.
    static class PlayFromBoot
    {
        const string Boot = "Assets/Hub/Boot.unity";

        // The test runner enters play mode from a scene of its own, which must stay the first.
        const string TestScene = "InitTestScene";

        [InitializeOnLoadMethod]
        static void Watch()
        {
            EditorSceneManager.activeSceneChangedInEditMode += (_, scene) => Set(scene);
            EditorSceneManager.sceneSaved += Set;
            EditorApplication.delayCall += () => Set(SceneManager.GetActiveScene());
        }

        static void Set(Scene active) =>
            EditorSceneManager.playModeStartScene = active.name.StartsWith(TestScene) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(Boot);
    }
}
