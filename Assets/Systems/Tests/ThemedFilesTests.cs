using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    // Every window, the hub and the bars of the games take their look from the theme, and can be read in each.
    public class ThemedFilesTests
    {
        const string OurArt = "Assets/UI/Art/"; // untinted pictures from elsewhere belong to a game or to an item
        static readonly string[] Shared = { "Assets/Hub/Root.prefab", "Assets/Systems/Meta/QuestsButton.prefab", "Assets/Games/Tiles/Level.prefab" };

        // What has a look of its own in every theme. File: path, * = anything.
        static readonly (string Where, string Why)[] Exceptions =
        {
            ("Hidden: Canvas/Station/Dusk", "the game's own background"),
            ("Merge: Canvas/Shop/Dusk", "the game's own background"),
            ("Tiles: Canvas/Route/Sky", "the game's own background"),
            ("Hidden: *Passenger ?/Dot ?", "its colour tells what is found, on a dark groove"),
            ("Hidden: *Place 1/Closed/Shade", "a shade over the game's picture"),
            ("Hidden: *Wish/Body/Hinted", "shines as the ring around the hinted thing in the scene"),
            ("Merge: Canvas/Shop/Safe area/Flash", "light on the game's picture"),
            ("Match3: Canvas/Play/Top/Limit", "turns red when it runs out, on the game's own background"),
            ("Match3: Canvas/Play/Top/Combo", "each combo has its colour, outlined"),
            ("Match3: Canvas/Play/Reshuffling", "a shade over the board"),
            ("*: Level/Canvas/Main/Plate/*", "on the game's own plate, outlined"),
            ("*: Level/Canvas/Express label", "gold as the express stamps, outlined"),
            ("*Window: *Stamp*/Count", "ink on the album's paper"),
            ("*Window: *Stamp*/Grey", "the part of a stamp that is not earned yet"),
            ("*: *Flights/Picture", "an item"),
            ("Hub: *Tile/Icon", "a game's picture"),
            ("DialogWindow: *Portrait", "a face"),
        };

        static IEnumerable<(string Path, GameObject Root)> Files()
        {
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("/Windows/") || Shared.Contains(p)))
                yield return (path, AssetDatabase.LoadAssetAtPath<GameObject>(path));
            foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Hub", "Assets/Games" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try { foreach (var root in scene.GetRootGameObjects()) yield return (path, root); }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
        }

        static string PathOf(Transform t) => t.parent == null ? t.name : $"{PathOf(t.parent)}/{t.name}";
        static bool Fits(string pattern, string name) => System.Text.RegularExpressions.Regex.IsMatch(name, $"^{System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".")}$");

        [Test]
        public void NothingHasALookOfItsOwn()
        {
            var loose = new List<string>();
            var used = new HashSet<string>();
            int found = 0;
            foreach (var (path, root) in Files())
                foreach (var graphic in root.GetComponentsInChildren<Graphic>(true).Where(g => g is Image or TMP_Text))
                {
                    found++;
                    if (graphic.GetComponent<Themed>() != null || graphic is Image { color: { a: 0 } } || graphic is Image image && image.sprite != null && image.color == Color.white && !AssetDatabase.GetAssetPath(image.sprite).StartsWith(OurArt)) continue;
                    string where = $"{Path.GetFileNameWithoutExtension(path)}: {PathOf(graphic.transform)}";
                    var allowed = Exceptions.Where(e => Fits(e.Where, where)).ToArray();
                    if (allowed.Length == 0) loose.Add(where);
                    foreach (var e in allowed) used.Add(e.Where);
                }
            Assert.Greater(found, 0);
            CollectionAssert.IsEmpty(loose);
            CollectionAssert.IsEmpty(Exceptions.Select(e => e.Where).Except(used), "an exception that nothing needs");
        }

        // Else the first scene loads a game's bundle, and the picture is built twice.
        [Test]
        public void TheThemesNeedNothingOfAGame()
        {
            var found = AssetDatabase.GetDependencies("Assets/UI/Themes/Themes.asset", true);
            Assert.Greater(found.Length, 2);
            CollectionAssert.IsEmpty(found.Where(p => p.StartsWith("Assets/Games/")));
        }

        // ---- Contrast, as WCAG counts it

        const float Least = 4.5f, LeastLarge = 3;
        static readonly Color GameDusk = new Color32(0x3d, 0x1f, 0x54, 255); // the lightest that the games have behind their texts

        // What each text stands on, the lowest first: the others lie over it. Null = its outline.
        static readonly (TextRole Text, bool Large, PictureRole[] On)[] Places =
        {
            (TextRole.Title, true, new[] { PictureRole.Panel }), (TextRole.Body, false, new[] { PictureRole.Panel }), (TextRole.Soft, false, new[] { PictureRole.Panel }),
            (TextRole.Warning, false, new[] { PictureRole.Panel }), (TextRole.Error, false, new[] { PictureRole.Panel }),
            (TextRole.Tile, false, new[] { PictureRole.Tile }), (TextRole.Tile, false, new[] { PictureRole.Groove, PictureRole.Choice }), (TextRole.Tile, false, new[] { PictureRole.Tile, PictureRole.TileOn }),
            (TextRole.TileTitle, true, new[] { PictureRole.Tile }), (TextRole.TileTitle, true, new[] { PictureRole.Tile, PictureRole.TileOn }),
            (TextRole.TileSoft, false, new[] { PictureRole.Tile }), (TextRole.TilePale, false, new[] { PictureRole.Tile }), (TextRole.TilePale, false, new[] { PictureRole.Tile, PictureRole.Lock }),
            (TextRole.Strong, false, new[] { PictureRole.Panel }), (TextRole.Strong, false, new[] { PictureRole.Tile }), (TextRole.Strong, false, new[] { PictureRole.Tile, PictureRole.TileOn }), (TextRole.Strong, false, new[] { PictureRole.Tile, PictureRole.Lock }),
            (TextRole.ButtonStrong, true, new[] { PictureRole.Button }), (TextRole.Count, true, null),
            (TextRole.Toast, false, new[] { PictureRole.TileOn }), (TextRole.Button, true, new[] { PictureRole.Button }),
            (TextRole.Groove, false, new[] { PictureRole.Groove }), (TextRole.Groove, false, new[] { PictureRole.Strip }),
            (TextRole.GrooveSoft, false, new[] { PictureRole.Groove }), (TextRole.GrooveSoft, false, new[] { PictureRole.Curtain }), (TextRole.GrooveSoft, false, new[] { PictureRole.Page }), (TextRole.GrooveFaint, false, new[] { PictureRole.Groove }), (TextRole.GrooveAccent, false, new[] { PictureRole.Groove }),
            (TextRole.GroovePale, false, new[] { PictureRole.Groove }), (TextRole.GroovePale, false, new[] { PictureRole.Strip }),
            (TextRole.Art, false, new PictureRole[0]), (TextRole.ArtSoft, false, new PictureRole[0]), (TextRole.ArtTitle, true, new PictureRole[0]),
            (TextRole.Outlined, true, null), (TextRole.OutlinedAccent, true, null), (TextRole.OutlinedGold, true, null), (TextRole.HubTitle, true, null),
        };

        [Test]
        public void EveryTextCanBeRead()
        {
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(TextRole)), Places.Select(p => p.Text).Distinct());
            var bad = new List<string>();
            foreach (var theme in ThemePreview.Asset.Themes)
                foreach (var (role, large, on) in Places)
                {
                    var text = theme.Find(role);
                    var backs = on == null ? new[] { text.Material.GetColor("_OutlineColor") } : on.Aggregate(new[] { GameDusk }, (below, picture) => Over(below, theme.Find(picture)));
                    float worst = backs.Min(b => Contrast(text.Color, b));
                    TestContext.WriteLine($"{theme.Id} {role} on {(on == null ? "its outline" : string.Join("+", on))}: {worst:0.0}");
                    if (worst < (large ? LeastLarge : Least)) bad.Add($"{theme.Id}: {role} on {(on == null ? "its outline" : string.Join("+", on))} has {worst:0.00}");
                }
            CollectionAssert.IsEmpty(bad);
        }

        // Down the middle of the part that is stretched: the texts are there.
        static Color[] Over(Color[] below, PictureStyle style)
        {
            const int Samples = 9;
            if (style.Sprite == null) return below.Select(b => Mix(b, style.Color)).ToArray();
            var file = new Texture2D(2, 2);
            try
            {
                file.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(style.Sprite)));
                float low = (style.Sprite.border.y + 1) / file.height, high = 1 - (style.Sprite.border.w + 1) / file.height;
                return Enumerable.Range(0, Samples).SelectMany(i =>
                {
                    var picture = file.GetPixelBilinear(0.5f, Mathf.Lerp(low, high, i / (Samples - 1f))) * style.Color;
                    return below.Select(b => Mix(b, picture));
                }).ToArray();
            }
            finally { Object.DestroyImmediate(file); }
        }

        static Color Mix(Color below, Color over) => Color.Lerp(below, new Color(over.r, over.g, over.b), over.a);

        static float Contrast(Color a, Color b)
        {
            float x = Light(a), y = Light(b);
            return (Mathf.Max(x, y) + 0.05f) / (Mathf.Min(x, y) + 0.05f);
        }

        static float Light(Color c) => 0.2126f * Mathf.GammaToLinearSpace(c.r) + 0.7152f * Mathf.GammaToLinearSpace(c.g) + 0.0722f * Mathf.GammaToLinearSpace(c.b);
    }
}
