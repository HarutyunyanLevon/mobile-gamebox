using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Gamebox.Core;
using Gamebox.UI;
using Gamebox.UI.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Gamebox.Tests
{
    public class ThemeTests : SystemTest
    {
        const string SettingsPrefab = "Assets/UI/Windows/SettingsWindow.prefab", Scratch = "Assets/ThemeTest";

        static ThemesAsset Asset => ThemePreview.Asset;
        static ThemeAsset Candy => Asset.Default;
        static ThemeAsset Garden => Asset.Find("garden");

        Themes Themes() => new(Asset, new Settings(Save), Cheats);
        string LastNote => Cheats.AppLog.Visible.Last().Text;

        [TearDown]
        public void Forget() => Themed.Theme = null;

        [Test]
        public void EveryThemeHasAStyleForEveryRole()
        {
            CollectionAssert.AllItemsAreUnique(Asset.Themes.Select(t => t.Id));
            foreach (var theme in Asset.Themes)
            {
                Assert.True(theme.Id != "" && theme.Title != "" && theme.Preview != null && theme.Click != null, theme.name);
                Assert.True(theme.Motion.Time > 0 && theme.Motion.Scale > 0 && theme.Motion.Curve.Evaluate(0) == 0 && Mathf.Approximately(theme.Motion.Curve.Evaluate(1), 1), $"{theme.name}: motion");
                CollectionAssert.AreEquivalent(Enum.GetValues(typeof(PictureRole)), theme.Pictures.Select(p => p.Role), theme.name);
                CollectionAssert.AreEquivalent(Enum.GetValues(typeof(TextRole)), theme.Texts.Select(t => t.Role), theme.name);
                foreach (var style in theme.Pictures)
                {
                    bool plain = style.Role is PictureRole.Shade or PictureRole.Curtain or PictureRole.Icon or PictureRole.Unlit or PictureRole.Page;
                    Assert.AreEqual(plain, style.Sprite == null, $"{theme.name}: {style.Role}");
                    Assert.Greater(style.PixelsPerUnit, 0, $"{theme.name}: {style.Role}");
                }
                foreach (var font in theme.Texts.Select(t => t.Font).Distinct()) Assert.True(Candy.Texts[0].Font.characterTable.All(c => font.HasCharacter((char)c.unicode)), $"{theme.name}: {font.name} has every character");
                foreach (var style in theme.Texts) Assert.True(style.Font != null && style.Material != null && style.Material.mainTexture == style.Font.atlasTexture, $"{theme.name}: {style.Role} has a font and a material of it");
            }
        }

        [Test]
        public void EveryThemeIsInTheMenu()
        {
            var items = TypeCache.GetMethodsWithAttribute<MenuItem>().Where(m => m.DeclaringType == typeof(ThemePreview)).SelectMany(m => m.GetCustomAttributes<MenuItem>()).Where(i => !i.validate).Select(i => i.menuItem.Split('/').Last());
            CollectionAssert.AreEquivalent(Asset.Themes.Select(t => t.Title), items);
        }

        // So a prefab looks right without the system, and a switch to the first theme brings back exactly what was there.
        [Test]
        public void FilesHoldTheFirstTheme()
        {
            int found = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)) Check(AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
            Assert.Greater(found, 0);
            foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Hub", "Assets/Games" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try { foreach (var root in scene.GetRootGameObjects()) Check(root, path); }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }

            void Check(GameObject root, string path)
            {
                foreach (var themed in root.GetComponentsInChildren<Themed>(true))
                {
                    found++;
                    string what = $"{path}: {themed.transform.parent?.name}/{themed.name}", was = Look(themed.gameObject);
                    themed.Show(Candy); // on the loaded prefab, never saved
                    Assert.AreEqual(was, Look(themed.gameObject), what);
                }
            }
        }

        static string Look(GameObject go) => string.Join("\n", go.GetComponents<Component>().Where(c => c is Graphic or SpriteRenderer or Selectable).Select(EditorJsonUtility.ToJson));

        [Test]
        public void TheChoiceSurvivesARestart()
        {
            var themes = Themes();
            Assert.AreSame(Candy, themes.Current, "a new player");
            int changes = 0;
            themes.Changed += () => changes++;
            themes.Use(Garden, "settings");
            Assert.AreEqual(("Theme Garden, from settings", 1), (LastNote, changes));
            themes.Use(Garden, "settings");
            Assert.AreEqual(1, changes, "the same again is no change");
            Restart();
            Assert.AreSame(Garden, Themes().Current);
        }

        [Test]
        public void AnUnknownIdIsKeptUntilThePlayerChooses()
        {
            new Settings(Save).Theme = "from a later version";
            Restart();
            var themes = Themes();
            Assert.AreSame(Candy, themes.Current);
            themes.Show();
            Restart();
            Assert.AreEqual("from a later version", new Settings(Save).Theme);
            Themes().Use(Candy, "settings");
            Restart();
            Assert.AreEqual(Candy.Id, new Settings(Save).Theme, "also when it is the one that is shown");
        }

        [Test]
        public void ASaveFromBeforeTheThemesHasTheFirst()
        {
            Save.Replace("settings {\"Sound\":false,\"Haptics\":true,\"ReduceMotion\":false}");
            var settings = new Settings(new SaveFile(Path));
            Assert.AreEqual((false, ""), (settings.Sound, settings.Theme));
        }

        [Test]
        public void NextGoesRound()
        {
            var themes = Themes();
            foreach (var theme in Asset.Themes.Skip(1).Append(Candy))
            {
                themes.Next("a test");
                Assert.AreSame(theme, themes.Current);
            }
        }

        // ---- The preview of the editor

        [Test]
        public void APreviewLeavesNothingInAScene()
        {
            var old = EditorSceneManager.GetSceneManagerSetup();
            string path = Scratch + ".unity";
            try
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefab));
                var loose = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefab)); // not an instance
                EditorSceneManager.SaveScene(scene, path);
                var saved = File.ReadAllBytes(path);

                ThemePreview.Use(Garden.Title);
                Assert.False(scene.isDirty, "looking is no change");
                AssertShows(Garden, loose);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                CollectionAssert.AreEqual(saved, File.ReadAllBytes(path), "the file");
                AssertShows(Garden, loose);
                ThemePreview.Stop();
                AssertShows(Candy, loose);
            }
            finally
            {
                ThemePreview.Stop();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(path);
                if (old.Any(s => s.path != "")) EditorSceneManager.RestoreSceneManagerSetup(old);
            }
        }

        // Its backdrop is no Graphic, and the camera stretches it to each theme's picture.
        [Test]
        public void APreviewLeavesNothingInTheHub()
        {
            var old = EditorSceneManager.GetSceneManagerSetup();
            string path = Scratch + "Hub.unity";
            AssetDatabase.CopyAsset("Assets/Hub/Hub.unity", path);
            try
            {
                var scene = EditorSceneManager.OpenScene(path);
                var camera = Object.FindAnyObjectByType<FitCamera>();
                var backdrop = Object.FindAnyObjectByType<ThemedBackdrop>().GetComponent<SpriteRenderer>();
                camera.Fit();
                Save();
                var saved = File.ReadAllBytes(path);
                ThemePreview.Use(Garden.Title);
                Assert.AreSame(Garden.Find(PictureRole.Backdrop).Sprite, backdrop.sprite);
                Save();
                CollectionAssert.AreEqual(saved, File.ReadAllBytes(path), "the file");

                void Save()
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                ThemePreview.Stop();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(path);
                if (old.Any(s => s.path != "")) EditorSceneManager.RestoreSceneManagerSetup(old);
            }
        }

        // A phone, a tall one and a tablet.
        [TestCase(1080, 1920)]
        [TestCase(1080, 2400)]
        [TestCase(1536, 2048)]
        public void TheBackdropCoversTheScreen(int width, int height)
        {
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Camera.prefab"));
            var target = new RenderTexture(width, height, 0);
            try
            {
                var camera = go.GetComponentInChildren<Camera>();
                var picture = go.GetComponentInChildren<SpriteRenderer>();
                camera.targetTexture = target;
                foreach (var theme in Asset.Themes)
                {
                    picture.sprite = theme.Find(PictureRole.Backdrop).Sprite;
                    go.GetComponentInChildren<FitCamera>().KeepsShape = theme.PictureBehind;
                    go.GetComponentInChildren<FitCamera>().Fit();
                    var scale = picture.transform.localScale;
                    Assert.GreaterOrEqual(picture.bounds.size.y, 2 * camera.orthographicSize - 0.001f, theme.Id);
                    Assert.GreaterOrEqual(picture.bounds.size.x, 2 * camera.orthographicSize * camera.aspect - 0.001f, theme.Id);
                    if (theme != Candy) Assert.AreEqual(scale.x, scale.y, 0.001f, $"{theme.Id}: a picture keeps its shape");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void APreviewLeavesNothingInAPrefab()
        {
            string path = Scratch + ".prefab";
            AssetDatabase.CopyAsset(SettingsPrefab, path);
            try
            {
                var stage = PrefabStageUtility.OpenPrefab(path);
                Save();
                var saved = File.ReadAllBytes(path);
                ThemePreview.Use(Garden.Title);
                Assert.False(stage.scene.isDirty, "looking is no change");
                AssertShows(Garden, stage.prefabContentsRoot);
                Save();
                CollectionAssert.AreEqual(saved, File.ReadAllBytes(path), "the file");
                AssertShows(Garden, stage.prefabContentsRoot);

                void Save()
                {
                    EditorSceneManager.MarkSceneDirty(stage.scene);
                    typeof(PrefabStage).GetMethod("Save", BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null).Invoke(stage, null);
                    Assert.False(stage.scene.isDirty, "saved");
                }
            }
            finally
            {
                ThemePreview.Stop();
                StageUtility.GoToMainStage();
                AssetDatabase.DeleteAsset(path);
            }
        }

        static void AssertShows(ThemeAsset theme, GameObject root)
        {
            Assert.AreSame(theme.Find(PictureRole.Panel).Sprite, root.GetComponentsInChildren<ThemedImage>(true).First(i => i.Role == PictureRole.Panel).GetComponent<Image>().sprite);
            Assert.AreEqual(theme.Find(TextRole.Title).Color, root.GetComponentsInChildren<ThemedText>(true).First(t => t.Role == TextRole.Title).GetComponent<TMP_Text>().color);
        }
    }
}
