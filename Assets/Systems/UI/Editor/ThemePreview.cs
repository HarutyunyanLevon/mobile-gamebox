using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gamebox.UI.Editor
{
    // Shows a theme on the open scenes and the open prefab, without play. Their files always hold the default one: it is put back before each save.
    [InitializeOnLoad]
    public static class ThemePreview
    {
        const string Menu = "Gamebox/Theme/", Shown = "Gamebox.Theme";
        const string Candy = "Candy", Post = "Post office", Garden = "Garden", Arcade = "Arcade"; // the titles: a menu cannot read the asset

        public static ThemesAsset Asset => AssetDatabase.LoadAssetAtPath<ThemesAsset>("Assets/UI/Themes/Themes.asset");

        static ThemeAsset Default => Asset is { } asset ? asset.Default : null;

        // Remembered while the Editor is open, also when it compiles.
        static ThemeAsset Theme
        {
            get => Asset is { } asset ? asset.Find(SessionState.GetString(Shown, "")) ?? asset.Default : null;
            set => SessionState.SetString(Shown, value.Id);
        }

        static ThemePreview()
        {
            EditorSceneManager.sceneSaving += (scene, _) => Show(scene, Default);
            EditorSceneManager.sceneSaved += scene => Show(scene, Theme);
            EditorSceneManager.sceneOpened += (scene, _) => Show(scene, Theme);
            PrefabStage.prefabSaving += root => Show(root, Default);
            PrefabStage.prefabSaved += _ => ShowAll(Theme);
            PrefabStage.prefabStageOpened += stage => Show(stage.prefabContentsRoot, Theme);
            AssemblyReloadEvents.beforeAssemblyReload += () => ShowAll(Default); // what it forgets here could get into a file
            EditorApplication.delayCall += () => ShowAll(Theme);
            EditorApplication.quitting += Stop;
            EditorApplication.playModeStateChanged += change => { if (change == PlayModeStateChange.ExitingEditMode) Stop(); };
        }

        [MenuItem(Menu + Candy)] static void ShowCandy() => Use(Candy);
        [MenuItem(Menu + Post)] static void ShowPost() => Use(Post);
        [MenuItem(Menu + Garden)] static void ShowGarden() => Use(Garden);
        [MenuItem(Menu + Arcade)] static void ShowArcade() => Use(Arcade);

        [MenuItem(Menu + Candy, true), MenuItem(Menu + Post, true), MenuItem(Menu + Garden, true), MenuItem(Menu + Arcade, true)]
        static bool CanShow()
        {
            foreach (var theme in Asset.Themes) UnityEditor.Menu.SetChecked(Menu + theme.Title, theme == Theme);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        public static void Use(string title)
        {
            if (Asset == null) return;
            Theme = Asset.Themes.Single(t => t.Title == title);
            ShowAll(Theme);
        }

        public static void Stop()
        {
            if (Default is { } theme) Use(theme.Title);
        }

        static void ShowAll(ThemeAsset theme)
        {
            if (EditorApplication.isPlaying) return;
            for (int i = 0; i < SceneManager.sceneCount; i++) Show(SceneManager.GetSceneAt(i), theme);
            if (PrefabStageUtility.GetCurrentPrefabStage() is { } stage) Show(stage.prefabContentsRoot, theme);
        }

        static void Show(Scene scene, ThemeAsset theme)
        {
            if (!scene.isLoaded) return;
            foreach (var root in scene.GetRootGameObjects()) Show(root, theme);
        }

        static void Show(GameObject root, ThemeAsset theme)
        {
            if (theme == null) return; // while the themes are not imported yet
            foreach (var themed in root.GetComponentsInChildren<Themed>(true)) themed.Show(theme);
        }
    }
}
